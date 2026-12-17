import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { CONFIG } from '../config/config';

const ABSOLUTE_URL = /^([a-z][a-z\d+\-.]*:)?\/\//i;

/** Prepends the BFF base URL to relative API requests. Static assets are left alone. */
export const baseUrlInterceptor: HttpInterceptorFn = (req, next) => {
  if (ABSOLUTE_URL.test(req.url) || !req.url.startsWith('/')) {
    return next(req);
  }
  const base = inject(CONFIG).values.APP_BFF_API_URL.replace(/\/$/, '');
  return next(req.clone({ url: `${base}${req.url}` }));
};
