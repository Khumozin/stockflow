import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { catchError, lastValueFrom, throwError } from 'rxjs';
import { validateImageFile } from '../../../../shared/utils/image-file';
import {
  ImageUploadUrl,
  Product,
  ProductInput,
  ProductUpdate,
} from '../product.model';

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

  /**
   * Uploads a product image: asks the BFF for a presigned URL, sends the file straight to S3,
   * then tells the BFF to attach it. The file never passes through the BFF.
   * @param id The product id.
   * @param file The image file (JPEG, PNG or WebP, at most 2 MB).
   * @throws Error when the file is invalid, the upload fails, or the backend rejects the image.
   */
  async uploadProductImage(id: string, file: File): Promise<void> {
    const problem = validateImageFile(file);
    if (problem) {
      throw new Error(problem);
    }

    const target = await lastValueFrom(
      this.#http
        .post<ImageUploadUrl>(`/products/${id}/image/upload-url`, {
          contentType: file.type,
          sizeBytes: file.size,
        })
        .pipe(catchError(this.#toError)),
    );

    // Absolute URL: the base-URL and auth interceptors leave it alone, so no token goes to S3.
    await lastValueFrom(
      this.#http
        .put(target.uploadUrl, file, { headers: { 'Content-Type': file.type } })
        .pipe(
          catchError(() =>
            throwError(
              () => new Error('Uploading the image to storage failed.'),
            ),
          ),
        ),
    );

    await lastValueFrom(
      this.#http
        .put<void>(`/products/${id}/image`, { objectKey: target.objectKey })
        .pipe(catchError(this.#toError)),
    );
  }

  #toError(e: HttpErrorResponse) {
    return throwError(
      () => new Error(e.error?.errorMessage ?? 'Something went wrong.'),
    );
  }
}
