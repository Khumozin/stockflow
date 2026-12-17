import { Routes } from '@angular/router';

const PRODUCTS_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./products'),
    data: { breadcrumb: 'Products' },
  },
];

export default PRODUCTS_ROUTES;
