import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../../app.routes';

const CATEGORIES = [{ id: 2, name: 'Tools' }];
const PRODUCT = {
  id: 7,
  sku: 'DRILL-7',
  price: 49.95,
  quantityInStock: 3,
  translations: [
    { languageCode: 'en', name: 'Cordless drill', description: null },
    { languageCode: 'fr', name: 'Perceuse', description: null },
  ],
  categories: CATEGORIES,
  gallery: [],
  coverImageUrl: null,
};

describe('Product editor', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('keeps form values on a SKU conflict and returns to the filtered first page after saving', async () => {
    const page = await RouterTestingHarness.create(
      '/products/new?search=drill&categoryId=2&page=3',
    );
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/categories').flush(CATEGORIES);
    page.detectChanges();

    const editor = page.routeNativeElement!;
    fill(editor, 'sku', 'DRILL-7');
    fill(editor, 'price', '49.95');
    fill(editor, 'quantityInStock', '3');
    fill(editor, 'name', 'Cordless drill');
    submit(editor);
    const firstSave = http.expectOne({ method: 'POST', url: '/api/products' });
    expect(firstSave.request.body).toEqual({
      sku: 'DRILL-7',
      price: 49.95,
      quantityInStock: 3,
      categoryIds: [],
      translations: [{ languageCode: 'en', name: 'Cordless drill', description: null }],
    });
    submit(editor);
    http.expectNone({ method: 'POST', url: '/api/products' });
    firstSave.flush(
      { errors: { sku: ['This SKU already exists.'] } },
      { status: 409, statusText: 'Conflict' },
    );
    page.detectChanges();
    expect(editor.querySelector('#sku-error')?.textContent).toContain('This SKU already exists.');
    expect(editor.querySelector<HTMLInputElement>('input[formControlName="name"]')?.value).toBe(
      'Cordless drill',
    );

    fill(editor, 'sku', 'DRILL-8');
    submit(editor);
    http
      .expectOne({ method: 'POST', url: '/api/products' })
      .flush({ ...PRODUCT, id: 8, sku: 'DRILL-8' });
    await page.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/products?search=drill&categoryId=2');
    http.expectOne('/api/categories').flush(CATEGORIES);
    http.expectOne('/api/products?search=drill&categoryId=2&page=1&pageSize=20').flush({
      items: [],
      page: 1,
      pageSize: 20,
      totalCount: 0,
    });
  });

  it('keeps edits visible after a stale write and sends the saved ETag and both collections', async () => {
    const page = await RouterTestingHarness.create('/products/7/edit');
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/categories').flush(CATEGORIES);
    http
      .expectOne('/api/products/7?language=en')
      .flush(PRODUCT, { headers: { ETag: '"old-token"' } });
    page.detectChanges();

    const editor = page.routeNativeElement!;
    expect(editor.querySelector<HTMLInputElement>('input[formControlName="sku"]')?.readOnly).toBe(
      true,
    );
    expect(editor.querySelectorAll('fieldset')).toHaveLength(2);
    fill(editor, 'price', '50');
    submit(editor);
    const update = http.expectOne({ method: 'PUT', url: '/api/products/7' });
    expect(update.request.headers.get('If-Match')).toBe('"old-token"');
    expect(update.request.body).toEqual({
      price: 50,
      quantityInStock: 3,
      categoryIds: [2],
      translations: PRODUCT.translations,
    });
    update.flush({}, { status: 412, statusText: 'Precondition Failed' });
    page.detectChanges();
    expect(editor.querySelector('[role="alert"]')?.textContent).toContain('This product changed');
    expect(editor.querySelector<HTMLInputElement>('input[formControlName="price"]')?.value).toBe(
      '50',
    );
    expect(editor.textContent).toContain('Reload latest version');
  });
});

function fill(editor: HTMLElement, control: string, value: string): void {
  const input = editor.querySelector<HTMLInputElement>(`input[formControlName="${control}"]`)!;
  input.value = value;
  input.dispatchEvent(new Event('input', { bubbles: true }));
}

function submit(editor: HTMLElement): void {
  editor
    .querySelector('form')!
    .dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
}
