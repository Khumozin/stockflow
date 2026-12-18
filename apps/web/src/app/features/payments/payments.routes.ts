import { Routes } from '@angular/router';

const PAYMENTS_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./payments'),
    data: { breadcrumb: 'Payments' },
  },
];

export default PAYMENTS_ROUTES;
