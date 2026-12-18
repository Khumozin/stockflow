import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { catchError, lastValueFrom, throwError } from 'rxjs';
import { Dashboard } from '../dashboard.model';

@Service()
export class DashboardService {
  readonly #http = inject(HttpClient);

  /**
   * Loads everything the dashboard shows in one request.
   * @returns Totals, low-stock products and recent movements, plus recent payments for Admin.
   * @throws Error with the backend error message when the request fails.
   */
  getDashboard(): Promise<Dashboard> {
    return lastValueFrom(
      this.#http
        .get<Dashboard>('/dashboard')
        .pipe(
          catchError((e: HttpErrorResponse) =>
            throwError(
              () => new Error(e.error?.errorMessage ?? 'Something went wrong.'),
            ),
          ),
        ),
    );
  }
}
