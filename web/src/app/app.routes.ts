import { Routes } from '@angular/router';
import type { ProductEditor } from './features/products/product-editor/product-editor';

const loadProductEditor = () =>
  import('./features/products/product-editor/product-editor').then(
    (module) => module.ProductEditor,
  );

const canLeaveProductEditor = (component: ProductEditor) => component.canLeave();

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'products' },
  {
    path: 'categories',
    loadComponent: () =>
      import('./features/categories/category-list/category-list').then(
        (module) => module.CategoryList,
      ),
  },
  {
    path: 'products',
    loadComponent: () =>
      import('./features/products/product-list/product-list').then((module) => module.ProductList),
  },
  {
    path: 'products/new',
    loadComponent: loadProductEditor,
    canDeactivate: [canLeaveProductEditor],
  },
  {
    path: 'products/:id/edit',
    loadComponent: loadProductEditor,
    canDeactivate: [canLeaveProductEditor],
  },
  {
    path: 'products/:id',
    loadComponent: () =>
      import('./features/products/product-details/product-details').then(
        (module) => module.ProductDetails,
      ),
  },
  { path: '**', redirectTo: 'products' },
];
