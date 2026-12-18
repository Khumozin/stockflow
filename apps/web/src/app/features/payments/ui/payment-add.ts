import { Component, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmSpinnerImports } from '@stockflow/helm/spinner';
import { injectQueryClient } from '@tanstack/angular-query-experimental';
import { BaseAddDialog } from '../../../shared/ui/dialog/base-add-dialog';
import { Dialog } from '../../../shared/ui/dialog/dialog';
import { PaymentsService } from '../data/internal/payments-service';
import { PaymentInput } from '../data/payment.model';
import { PaymentForm } from './payment-form';

@Component({
  selector: 'app-payment-add',
  imports: [
    ReactiveFormsModule,
    HlmButtonImports,
    HlmSpinnerImports,
    Dialog,
    PaymentForm,
  ],
  template: `
    <form [formGroup]="_form" (ngSubmit)="submit()" novalidate>
      <app-dialog
        [title]="_context.title"
        [description]="_context.description"
        [icon]="_context.icon">
        <app-payment-form content [controlKey]="formKey" />
        <div actions class="flex gap-2">
          <button hlmBtn type="button" variant="outline" (click)="cancel()">
            Cancel
          </button>
          <button hlmBtn type="submit" [disabled]="isLoading()">
            @if (isLoading()) {
              <hlm-spinner />
            }
            Start payment
          </button>
        </div>
      </app-dialog>
    </form>
  `,
  styles: '',
})
export default class PaymentAdd extends BaseAddDialog<PaymentInput> {
  readonly #payments = inject(PaymentsService);
  readonly #queryClient = injectQueryClient();

  protected readonly formKey = 'payment';
  protected readonly entityName = 'payment';

  protected async addFn(value: PaymentInput): Promise<unknown> {
    const payment = await this.#payments.createPayment(value);
    if (payment.status === 'FAILED') {
      // The attempt is recorded, so the history needs refreshing even though the dialog stays open.
      await this.#queryClient.invalidateQueries({ queryKey: ['payments'] });
      throw new Error(
        payment.failureReason ?? 'The payment could not be started.',
      );
    }
    return payment;
  }

  protected invalidateKeys() {
    return [['payments']];
  }
}
