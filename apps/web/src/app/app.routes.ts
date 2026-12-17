import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth-guard';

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
    ],
  },
  { path: '**', redirectTo: '' },
];
