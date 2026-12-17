import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { catchError, lastValueFrom, throwError } from 'rxjs';
import { Supplier, SupplierInput } from '../supplier.model';

@Service()
export class SuppliersService {
  readonly #http = inject(HttpClient);

  /**
   * Loads all suppliers.
   * @returns The suppliers, sorted by name by the API.
   * @throws Error with the backend error message when the request fails.
   */
  getAllSuppliers(): Promise<Supplier[]> {
    return lastValueFrom(
      this.#http.get<Supplier[]>('/suppliers').pipe(catchError(this.#toError)),
    );
  }

  /**
   * Creates a supplier.
   * @param supplier The supplier fields.
   * @returns The id of the new supplier.
   * @throws Error with the backend error message when validation or the request fails.
   */
  createSupplier(supplier: SupplierInput): Promise<{ id: string }> {
    return lastValueFrom(
      this.#http
        .post<{ id: string }>('/suppliers', supplier)
        .pipe(catchError(this.#toError)),
    );
  }

  /**
   * Updates a supplier.
   * @param id The supplier id.
   * @param supplier The new supplier fields.
   * @throws Error with the backend error message when the supplier is missing or invalid.
   */
  updateSupplier(id: string, supplier: SupplierInput): Promise<void> {
    return lastValueFrom(
      this.#http
        .put<void>(`/suppliers/${id}`, supplier)
        .pipe(catchError(this.#toError)),
    );
  }

  #toError(e: HttpErrorResponse) {
    return throwError(
      () => new Error(e.error?.errorMessage ?? 'Something went wrong.'),
    );
  }
}
