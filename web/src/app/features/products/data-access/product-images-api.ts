import { HttpClient, HttpEventType } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map } from 'rxjs';
import { API_BASE_URL, resolveApiUrl } from '../../../core/http/api-base-url';
import type { ProductImage } from './product-contracts';

@Injectable({ providedIn: 'root' })
export class ProductImagesApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  upload(productId: number, file: File) {
    const form = new FormData();
    form.append('file', file);
    return this.http
      .post<ProductImage>(this.imagesUrl(productId), form, {
        observe: 'events',
        reportUploadProgress: true,
      })
      .pipe(
        map((event) => {
          if (event.type !== HttpEventType.Response || !event.body) {
            return event;
          }

          return event.clone({
            body: { ...event.body, url: resolveApiUrl(this.baseUrl, event.body.url) },
          });
        }),
      );
  }

  imageUrl(productId: number, imageId: number) {
    return `${this.imagesUrl(productId)}/${imageId}`;
  }

  delete(productId: number, imageId: number) {
    return this.http.delete<void>(this.imageUrl(productId, imageId));
  }

  private imagesUrl(productId: number) {
    return `${this.baseUrl}/products/${productId}/images`;
  }
}
