import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { catchError, lastValueFrom, throwError } from 'rxjs';
import { StockAdjustmentInput, StockMovement } from '../stock-movement.model';

@Service()
export class InventoryService {
  readonly #http = inject(HttpClient);

  /**
   * Loads the stock movement history, newest first.
   * @returns The movements with product names and SKUs.
   * @throws Error with the backend error message when the request fails.
   */
  getMovements(): Promise<StockMovement[]> {
    return lastValueFrom(
      this.#http
        .get<StockMovement[]>('/stock-movements')
        .pipe(catchError(this.#toError)),
    );
  }

  /**
   * Records a stock increase or decrease for a product.
   * @param adjustment The product, direction, quantity and reason.
   * @returns The movement that was recorded.
   * @throws Error with the backend message, for example when stock would go below zero
   *   or Staff try to increase stock.
   */
  adjustStock(adjustment: StockAdjustmentInput): Promise<StockMovement> {
    const { productId, ...body } = adjustment;
    return lastValueFrom(
      this.#http
        .post<StockMovement>(`/products/${productId}/stock-adjustments`, body)
        .pipe(catchError(this.#toError)),
    );
  }

  #toError(e: HttpErrorResponse) {
    return throwError(
      () => new Error(e.error?.errorMessage ?? 'Something went wrong.'),
    );
  }
}
