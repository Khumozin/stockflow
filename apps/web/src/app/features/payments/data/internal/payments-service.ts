import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { catchError, lastValueFrom, throwError } from 'rxjs';
import { Payment, PaymentInput } from '../payment.model';

@Service()
export class PaymentsService {
  readonly #http = inject(HttpClient);

  /**
   * Loads the payment history, newest first.
   * @returns The payments.
   * @throws Error with the backend error message when the request fails.
   */
  getAllPayments(): Promise<Payment[]> {
    return lastValueFrom(
      this.#http.get<Payment[]>('/payments').pipe(catchError(this.#toError)),
    );
  }

  /**
   * Starts a payment to a supplier for one invoice.
   * @param payment The supplier, invoice reference and amount in rand.
   * @returns The new payment. It is PENDING until the provider confirms it, or FAILED
   *   (with a reason) if the provider could not start it.
   * @throws Error with the backend message, for example when the supplier does not exist.
   */
  createPayment(payment: PaymentInput): Promise<Payment> {
    return lastValueFrom(
      this.#http
        .post<Payment>('/payments', payment)
        .pipe(catchError(this.#toError)),
    );
  }

  /**
   * Asks the backend to re-check a payment with the payment provider and returns the verified state.
   * The browser never decides a payment's outcome: coming back from the bank only triggers this check.
   * @param id The payment id.
   * @returns The payment with its current verified status.
   * @throws Error with the backend error message when the payment is missing.
   */
  refreshPayment(id: string): Promise<Payment> {
    return lastValueFrom(
      this.#http
        .post<Payment>(`/payments/${id}/refresh`, null)
        .pipe(catchError(this.#toError)),
    );
  }

  #toError(e: HttpErrorResponse) {
    return throwError(
      () => new Error(e.error?.errorMessage ?? 'Something went wrong.'),
    );
  }
}
