import { Component, inject, input, OnDestroy, OnInit } from '@angular/core';
import {
  ControlContainer,
  FormGroup,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { HlmFieldImports } from '@stockflow/helm/field';
import { HlmInputImports } from '@stockflow/helm/input';
import { injectQuery } from '@tanstack/angular-query-experimental';
import { SuppliersService } from '../../suppliers/data/internal/suppliers-service';
import { Supplier } from '../../suppliers/data/supplier.model';

/** Payment fields. Registers itself under `controlKey` in the parent form. */
@Component({
  selector: 'app-payment-form',
  imports: [ReactiveFormsModule, HlmFieldImports, HlmInputImports],
  viewProviders: [
    {
      provide: ControlContainer,
      useFactory: () => inject(ControlContainer, { skipSelf: true }),
    },
  ],
  template: `
    <fieldset hlmFieldSet [formGroupName]="controlKey()">
      <div hlmFieldGroup>
        <div hlmField>
          <label hlmFieldLabel for="payment-supplier">Supplier</label>
          <select hlmInput id="payment-supplier" formControlName="supplierId">
            <option value="" disabled>Select a supplier</option>
            @for (supplier of _suppliers(); track supplier.id) {
              <option [value]="supplier.id">{{ supplier.name }}</option>
            }
          </select>
          <hlm-field-error validator="required">
            Supplier is required.
          </hlm-field-error>
        </div>
        <div hlmField>
          <label hlmFieldLabel for="payment-invoice">Invoice reference</label>
          <input
            hlmInput
            id="payment-invoice"
            formControlName="invoiceReference" />
          <hlm-field-error validator="required">
            Invoice reference is required.
          </hlm-field-error>
          <hlm-field-error validator="maxlength">
            Invoice reference must not exceed 20 characters.
          </hlm-field-error>
          <hlm-field-error validator="pattern">
            Invoice reference may only contain letters, numbers, dots, dashes,
            slashes and underscores.
          </hlm-field-error>
        </div>
        <div hlmField>
          <label hlmFieldLabel for="payment-amount">Amount (ZAR)</label>
          <input
            hlmInput
            id="payment-amount"
            type="number"
            step="0.01"
            formControlName="amount" />
          <hlm-field-error validator="required">
            Amount is required.
          </hlm-field-error>
          <hlm-field-error validator="min">
            Amount must be greater than zero.
          </hlm-field-error>
          <hlm-field-error validator="max">
            Amount must not exceed 10000000.
          </hlm-field-error>
          <hlm-field-error validator="pattern">
            Amount can have at most two decimal places.
          </hlm-field-error>
        </div>
      </div>
    </fieldset>
  `,
  styles: '',
})
export class PaymentForm implements OnInit, OnDestroy {
  readonly #parent = inject(ControlContainer);
  readonly #fb = inject(NonNullableFormBuilder);
  readonly #suppliersService = inject(SuppliersService);

  readonly controlKey = input.required<string>();

  readonly #suppliersQuery = injectQuery(() => ({
    queryKey: ['suppliers'],
    queryFn: () => this.#suppliersService.getAllSuppliers(),
    initialData: [] as Supplier[],
  }));
  protected readonly _suppliers = this.#suppliersQuery.data;

  protected readonly _form = this.#fb.group({
    supplierId: ['', [Validators.required]],
    invoiceReference: [
      '',
      [
        Validators.required,
        Validators.maxLength(20),
        Validators.pattern(/^[A-Za-z0-9._/-]+$/),
      ],
    ],
    amount: [
      0,
      [
        Validators.required,
        Validators.min(0.01),
        Validators.max(10_000_000),
        Validators.pattern(/^\d+(\.\d{1,2})?$/),
      ],
    ],
  });

  ngOnInit(): void {
    (this.#parent.control as FormGroup).addControl(
      this.controlKey(),
      this._form,
    );
  }

  ngOnDestroy(): void {
    (this.#parent.control as FormGroup).removeControl(this.controlKey());
  }
}
