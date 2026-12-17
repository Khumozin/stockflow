import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { from, switchMap, tap } from 'rxjs';
import { CONFIG } from '../config/config';
import { AuthService } from './auth-service';

/** Adds the Cognito access token to requests that target the BFF, and handles 401 responses. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const bffUrl = inject(CONFIG).values.APP_BFF_API_URL.replace(/\/$/, '');

  if (!req.url.startsWith(bffUrl)) {
    return next(req);
  }

  return from(auth.getAccessToken()).pipe(
    switchMap(token =>
      next(
        token
          ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
          : req,
      ),
    ),
    tap({
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401) {
          auth.clearSession();
          void router.navigate(['/login']);
        }
      },
    }),
  );
};
