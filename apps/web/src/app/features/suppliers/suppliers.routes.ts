import { Routes } from '@angular/router';

const SUPPLIERS_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./suppliers'),
    data: { breadcrumb: 'Suppliers' },
  },
];

export default SUPPLIERS_ROUTES;
