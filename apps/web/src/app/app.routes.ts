import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth-guard';
import { roleGuard } from './core/auth/role-guard';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/login/login') },
  {
    path: 'auth/callback',
    loadComponent: () => import('./features/login/auth-callback'),
  },
  {
    path: '',
    loadComponent: () => import('./core/components/main-layout'),
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        data: { breadcrumb: 'Dashboard' },
        loadComponent: () => import('./features/dashboard/dashboard'),
      },
      {
        path: 'products',
        loadChildren: () => import('./features/products/products.routes'),
      },
      {
        path: 'inventory',
        loadChildren: () => import('./features/inventory/inventory.routes'),
      },
      {
        path: 'payments',
        canActivate: [roleGuard('Admin')],
        loadChildren: () => import('./features/payments/payments.routes'),
      },
      {
        path: 'suppliers',
        canActivate: [roleGuard('Admin')],
        loadChildren: () => import('./features/suppliers/suppliers.routes'),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
