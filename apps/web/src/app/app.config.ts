import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
  provideZonelessChangeDetection,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import {
  provideTanStackQuery,
  QueryClient,
} from '@tanstack/angular-query-experimental';
import { withDevtools } from '@tanstack/angular-query-experimental/devtools';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth-interceptor';
import { CONFIG, provideConfig } from './core/config/config';
import { baseUrlInterceptor } from './core/interceptors/base-url-interceptor';
import { ThemeService } from './core/services/theme-service';

export const appConfig: ApplicationConfig = {
  providers: [
    provideAppInitializer(() => inject(CONFIG).load()),
    provideAppInitializer(() => inject(ThemeService).init()),
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideHttpClient(withInterceptors([baseUrlInterceptor, authInterceptor])),
    provideRouter(routes),
    provideConfig(),
    provideTanStackQuery(new QueryClient(), withDevtools()),
  ],
};
