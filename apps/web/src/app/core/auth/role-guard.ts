import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth-service';
import { Role } from './auth.model';

/** Allows users holding at least one of the given roles. Others go to the dashboard. */
export const roleGuard =
  (...allowed: Role[]): CanActivateFn =>
  () => {
    const auth = inject(AuthService);
    return (
      auth.hasRole(...allowed) || inject(Router).createUrlTree(['/dashboard'])
    );
  };
