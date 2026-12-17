import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { catchError, lastValueFrom, throwError } from 'rxjs';
import { Product, ProductInput, ProductUpdate } from '../product.model';

@Service()
export class ProductsService {
  readonly #http = inject(HttpClient);

  /**
   * Loads all products with their supplier names.
   * @returns The products.
   * @throws Error with the backend error message when the request fails.
   */
  getAllProducts(): Promise<Product[]> {
    return lastValueFrom(
      this.#http.get<Product[]>('/products').pipe(catchError(this.#toError)),
    );
  }

  /**
   * Creates a product. A non-zero quantity is recorded as the opening stock movement.
   * @param product The product fields.
   * @returns The id of the new product.
   * @throws Error with the backend message, for example when the SKU already exists.
   */
  createProduct(product: ProductInput): Promise<{ id: string }> {
    return lastValueFrom(
      this.#http
        .post<{ id: string }>('/products', product)
        .pipe(catchError(this.#toError)),
    );
  }

  /**
   * Updates the editable fields of a product.
   * @param id The product id.
   * @param product The new field values.
   * @throws Error with the backend error message when the product is missing or invalid.
   */
  updateProduct(id: string, product: ProductUpdate): Promise<void> {
    return lastValueFrom(
      this.#http
        .put<void>(`/products/${id}`, product)
        .pipe(catchError(this.#toError)),
    );
  }

  /**
   * Deletes a product.
   * @param id The product id.
   * @throws Error with the backend error message when the product is missing.
   */
  deleteProduct(id: string): Promise<void> {
    return lastValueFrom(
      this.#http
        .delete<void>(`/products/${id}`)
        .pipe(catchError(this.#toError)),
    );
  }

  #toError(e: HttpErrorResponse) {
    return throwError(
      () => new Error(e.error?.errorMessage ?? 'Something went wrong.'),
    );
  }
}
