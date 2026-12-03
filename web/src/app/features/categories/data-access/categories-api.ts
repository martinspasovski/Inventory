import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { API_BASE_URL } from '../../../core/http/api-base-url';

export interface Category {
  id: number;
  name: string;
}

@Injectable({ providedIn: 'root' })
export class CategoriesApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/categories`;

  list() {
    return this.http.get<Category[]>(this.url);
  }

  create(name: string) {
    return this.http.post<Category>(this.url, { name });
  }

  rename(id: number, name: string) {
    return this.http.put<void>(`${this.url}/${id}`, { name });
  }
}
