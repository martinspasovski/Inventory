import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map } from 'rxjs';
import { API_BASE_URL, resolveApiUrl } from '../../../core/http/api-base-url';
import type {
  CreatedProduct,
  CreateProductInput,
  ProductDetails,
  ProductInput,
  ProductListQuery,
  ProductPage,
} from './product-contracts';

const IF_MATCH_HEADER = 'If-Match';

@Injectable({ providedIn: 'root' })
export class ProductsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);
  private readonly url = `${this.baseUrl}/products`;

  list(query: ProductListQuery = {}) {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined) {
        params = params.set(key, value);
      }
    }
    return this.http.get<ProductPage>(this.url, { params }).pipe(
      map((page) => ({
        ...page,
        items: page.items.map((item) => ({
          ...item,
          coverImageUrl: this.coverUrl(item.coverImageUrl),
        })),
      })),
    );
  }

  details(id: number, language?: string) {
    return this.http
      .get<ProductDetails>(`${this.url}/${id}`, {
        observe: 'response',
        params: language ? { language } : {},
      })
      .pipe(
        map((response) => {
          const product = response.body;
          if (!product) {
            return response;
          }

          return response.clone({
            body: {
              ...product,
              coverImageUrl: this.coverUrl(product.coverImageUrl),
              gallery: product.gallery.map((image) => ({
                ...image,
                url: resolveApiUrl(this.baseUrl, image.url),
              })),
            },
          });
        }),
      );
  }

  create(product: CreateProductInput) {
    return this.http.post<CreatedProduct>(this.url, product);
  }

  update(id: number, product: ProductInput, etag: string) {
    return this.http.put<void>(`${this.url}/${id}`, product, {
      headers: { [IF_MATCH_HEADER]: etag },
    });
  }

  delete(id: number, etag: string) {
    return this.http.delete<void>(`${this.url}/${id}`, {
      headers: { [IF_MATCH_HEADER]: etag },
    });
  }

  private coverUrl(url: string | null): string | null {
    return url === null ? null : resolveApiUrl(this.baseUrl, url);
  }
}
