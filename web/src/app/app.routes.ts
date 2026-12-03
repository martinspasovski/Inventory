import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'products' },
  {
    path: 'products',
    loadComponent: () =>
      import('./features/products/product-overview').then((module) => module.ProductOverview),
  },
  { path: '**', redirectTo: 'products' },
];
