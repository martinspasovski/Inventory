import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'products' },
  {
    path: 'products',
    loadComponent: () =>
      import('./features/products/product-list/product-list').then((module) => module.ProductList),
  },
  {
    path: 'products/new',
    loadComponent: () =>
      import('./features/products/product-entry').then((module) => module.ProductEntry),
    data: {
      heading: 'New product',
      message: 'Product creation will be available with the product editor.',
    },
  },
  {
    path: 'products/:id/edit',
    loadComponent: () =>
      import('./features/products/product-entry').then((module) => module.ProductEntry),
    data: {
      heading: 'Edit product',
      message: 'Product editing will be available with the product editor.',
    },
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
