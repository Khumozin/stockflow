import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth-service';

/** Allows signed-in users; everyone else goes to the login page and returns afterwards. */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  if (auth.isAuthenticated()) {
    return true;
  }
  auth.setReturnUrl(state.url);
  return inject(Router).createUrlTree(['/login']);
};
