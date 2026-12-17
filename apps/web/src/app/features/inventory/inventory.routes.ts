import { Routes } from '@angular/router';

const INVENTORY_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./inventory'),
    data: { breadcrumb: 'Inventory' },
  },
];

export default INVENTORY_ROUTES;
