import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ProductList } from './product-list';

describe('Inventory grid', () => {
  it('recovers a missing page without clearing the search or category filter', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'products', component: ProductList }]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });

    const harness = await RouterTestingHarness.create('/products?search=drill&categoryId=2&page=4');
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/categories').flush([{ id: 2, name: 'Tools' }]);
    http.expectOne('/api/products?search=drill&categoryId=2&page=4&pageSize=20').flush({
      items: [],
      page: 4,
      pageSize: 20,
      totalCount: 21,
    });

    await harness.fixture.whenStable();
    const router = TestBed.inject(Router);
    expect(router.url).toBe('/products?search=drill&categoryId=2&page=2');
    http.expectOne('/api/products?search=drill&categoryId=2&page=2&pageSize=20').flush({
      items: [
        {
          id: 7,
          name: 'Cordless drill',
          sku: 'DRILL-7',
          price: 49.95,
          quantityInStock: 3,
          categories: [{ id: 2, name: 'Tools' }],
          coverImageUrl: null,
        },
      ],
      page: 2,
      pageSize: 20,
      totalCount: 21,
    });
    harness.detectChanges();
    const link = harness.routeNativeElement?.querySelector('table a');
    expect(link?.textContent?.trim()).toBe('Cordless drill');
    expect(link?.getAttribute('href')).toBe('/products/7?search=drill&categoryId=2&page=2');
    http.verify();
  });
});
