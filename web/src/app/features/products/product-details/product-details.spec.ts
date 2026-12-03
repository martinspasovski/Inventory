import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../../app.routes';

describe('Product details', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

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
