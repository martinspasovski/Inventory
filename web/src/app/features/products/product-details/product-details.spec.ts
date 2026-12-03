import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { firstValueFrom } from 'rxjs';
import { routes } from '../../../app.routes';

describe('Product details', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('identifies the product in the confirmation and sends no delete when cancelled', async () => {
    const page = await RouterTestingHarness.create('/products/7');
    const http = TestBed.inject(HttpTestingController);
    loadProduct(http, '"original-token"');
    page.detectChanges();
    const dialog = openDeleteDialog(page);
    expect(dialog.textContent).toContain('Cordless drill');
    expect(dialog.textContent).toContain('DRILL-7');
    await choose(dialog, 'Cancel');
    http.expectNone({ method: 'DELETE', url: '/api/products/7' });
    expect(page.routeNativeElement?.querySelector('h1')?.textContent).toBe('Cordless drill');
  });

  it('recovers from a failed and stale delete, then returns to the last valid filtered page', async () => {
    const page = await RouterTestingHarness.create('/products/7?search=drill&categoryId=2&page=3');
    const http = TestBed.inject(HttpTestingController);
    const url = '/api/products/7';
    loadProduct(http, '"original-token"');
    page.detectChanges();

    await choose(openDeleteDialog(page), 'Delete product');
    const failed = http.expectOne({ method: 'DELETE', url });
    expect(failed.request.headers.get('If-Match')).toBe('"original-token"');
    failed.flush({}, { status: 503, statusText: 'Unavailable' });
    page.detectChanges();
    expect(page.routeNativeElement?.querySelector('[role="alert"]')?.textContent).toContain(
      'Try deleting',
    );
    expect(page.routeNativeElement?.querySelector('h1')?.textContent).toBe('Cordless drill');

    await choose(openDeleteDialog(page), 'Delete product');
    http
      .expectOne({ method: 'DELETE', url })
      .flush({}, { status: 412, statusText: 'Precondition Failed' });
    page.detectChanges();
    expect(page.routeNativeElement?.textContent).toContain('This product changed');
    expect(button(page.routeNativeElement!, 'Delete product').disabled).toBe(true);
    button(page.routeNativeElement!, 'Reload product').click();
    loadProduct(http, '"new-token"');
    page.detectChanges();

    await choose(openDeleteDialog(page), 'Delete product');
    const deletion = http.expectOne({ method: 'DELETE', url });
    expect(deletion.request.headers.get('If-Match')).toBe('"new-token"');
    deletion.flush(null, { status: 204, statusText: 'No Content' });
    await page.fixture.whenStable();
    http.expectOne('/api/categories').flush([{ id: 2, name: 'Tools' }]);
    http.expectOne('/api/products?search=drill&categoryId=2&page=3&pageSize=20').flush({
      items: [],
      page: 3,
      pageSize: 20,
      totalCount: 26,
    });
    await page.fixture.whenStable();
    http.expectOne('/api/products?search=drill&categoryId=2&page=2&pageSize=20').flush({
      items: [],
      page: 2,
      pageSize: 20,
      totalCount: 26,
    });
    expect(TestBed.inject(Router).url).toBe('/products?search=drill&categoryId=2&page=2');
  });

  it('shows the English translation and first gallery image and preserves grid navigation', async () => {
    const query = 'search=drill&categoryId=2&page=3';
    const harness = await RouterTestingHarness.create(`/products/7?${query}`);
    TestBed.inject(HttpTestingController)
      .expectOne('/api/products/7?language=en')
      .flush({
        id: 7,
        sku: 'DRILL-7',
        price: 49.95,
        quantityInStock: 3,
        translations: [
          { languageCode: 'fr', name: 'Perceuse', description: null },
          { languageCode: 'en', name: 'Cordless drill', description: 'Includes battery' },
        ],
        categories: [{ id: 2, name: 'Tools' }],
        gallery: [
          { id: 6, url: '/products/7/images/6' },
          { id: 3, url: '/products/7/images/3' },
        ],
        coverImageUrl: '/products/7/images/3',
      });
    harness.detectChanges();

    const page = harness.routeNativeElement;
    expect(page?.querySelector('h1')?.textContent).toBe('Cordless drill');
    expect(page?.textContent).toContain('Includes battery');
    expect(page?.querySelector('.cover img')?.getAttribute('src')).toBe('/api/products/7/images/3');
    expect([...page!.querySelectorAll('a')].map((link) => link.getAttribute('href'))).toEqual([
      `/products?${query}`,
      `/products/7/edit?${query}`,
    ]);
  });

  it('retries a failed request and then shows a distinct missing-product state', async () => {
    const harness = await RouterTestingHarness.create('/products/7');
    const http = TestBed.inject(HttpTestingController);
    const url = '/api/products/7?language=en';
    expect(harness.routeNativeElement?.textContent).toContain('Loading product details');
    http.expectOne(url).flush({}, { status: 503, statusText: 'Service Unavailable' });
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('[role="alert"]')?.textContent).toContain(
      'Product details could not be loaded.',
    );
    harness.routeNativeElement?.querySelector('button')?.click();
    http.expectOne(url).flush({}, { status: 404, statusText: 'Not Found' });
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe('Product not found');
    expect(harness.routeNativeElement?.querySelector('button')).toBeNull();
  });
});

function loadProduct(http: HttpTestingController, etag: string): void {
  http.expectOne('/api/products/7?language=en').flush(
    {
      id: 7,
      sku: 'DRILL-7',
      price: 49.95,
      quantityInStock: 3,
      translations: [{ languageCode: 'en', name: 'Cordless drill', description: null }],
      categories: [],
      gallery: [],
      coverImageUrl: null,
    },
    { headers: { ETag: etag } },
  );
}

function openDeleteDialog(page: RouterTestingHarness): Element {
  button(page.routeNativeElement!, 'Delete product').click();
  page.detectChanges();
  return document.querySelector('mat-dialog-container')!;
}

async function choose(dialog: Element, label: string): Promise<void> {
  const closed = firstValueFrom(TestBed.inject(MatDialog).openDialogs[0].afterClosed());
  button(dialog, label).click();
  await closed;
}

function button(element: Element, label: string): HTMLButtonElement {
  return [...element.querySelectorAll('button')].find(
    (item) => item.textContent?.trim() === label,
  )!;
}
