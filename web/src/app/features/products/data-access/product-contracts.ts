import type { Category } from '../../categories/data-access/categories-api';

export interface ProductListQuery {
  search?: string;
  categoryId?: number;
  language?: string;
  page?: number;
  pageSize?: number;
}

export interface ProductListItem {
  id: number;
  name: string;
  sku: string;
  price: number;
  quantityInStock: number;
  categories: Category[];
  coverImageUrl: string | null;
}

export interface ProductPage {
  items: ProductListItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface Translation {
  languageCode: string;
  name: string;
  description: string | null;
}

export interface ProductImage {
  id: number;
  url: string;
}

export interface ProductInput {
  price: number;
  quantityInStock: number;
  translations: Translation[];
  categoryIds: number[];
}

export interface CreateProductInput extends ProductInput {
  sku: string;
}

export interface CreatedProduct {
  id: number;
  sku: string;
  price: number;
  quantityInStock: number;
  translations: Translation[];
  categories: Category[];
}

export interface ProductDetails extends CreatedProduct {
  resolvedLanguageCode: string;
  gallery: ProductImage[];
  coverImageUrl: string | null;
}
