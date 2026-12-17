import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  provideRouter,
  Router,
  RouterStateSnapshot,
} from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { authGuard } from './auth-guard';
import { AuthService } from './auth-service';
import { roleGuard } from './role-guard';

const isAuthenticated = signal(false);
const setReturnUrl = vi.fn();
const hasRole = vi.fn<(...roles: string[]) => boolean>();

const route = {} as ActivatedRouteSnapshot;
const state = { url: '/products' } as RouterStateSnapshot;

describe('route guards', () => {
  beforeEach(() => {
    isAuthenticated.set(false);
    setReturnUrl.mockClear();
    hasRole.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        {
          provide: AuthService,
          useValue: { isAuthenticated, setReturnUrl, hasRole },
        },
      ],
    });
  });

  describe('authGuard', () => {
    it('should allow navigation when the user is authenticated', () => {
      isAuthenticated.set(true);
      expect(TestBed.runInInjectionContext(() => authGuard(route, state))).toBe(
        true,
      );
    });

    it('should redirect to /login and remember the return url when unauthenticated', () => {
      const result = TestBed.runInInjectionContext(() =>
        authGuard(route, state),
      );
      expect(
        TestBed.inject(Router).serializeUrl(
          result as ReturnType<Router['createUrlTree']>,
        ),
      ).toBe('/login');
      expect(setReturnUrl).toHaveBeenCalledWith('/products');
    });
  });

  describe('roleGuard', () => {
    it('should allow navigation when the user holds an allowed role', () => {
      hasRole.mockReturnValue(true);
      expect(
        TestBed.runInInjectionContext(() => roleGuard('Admin')(route, state)),
      ).toBe(true);
      expect(hasRole).toHaveBeenCalledWith('Admin');
    });

    it('should redirect to /dashboard when the user lacks the role', () => {
      hasRole.mockReturnValue(false);
      const result = TestBed.runInInjectionContext(() =>
        roleGuard('Admin')(route, state),
      );
      expect(
        TestBed.inject(Router).serializeUrl(
          result as ReturnType<Router['createUrlTree']>,
        ),
      ).toBe('/dashboard');
    });
  });
});
