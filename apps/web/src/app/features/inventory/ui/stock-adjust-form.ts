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
import { AuthService } from '../../../core/auth/auth-service';
import { ProductsService } from '../../products/data/internal/products-service';
import { Product } from '../../products/data/product.model';
import { StockMovementType } from '../data/stock-movement.model';

/**
 * Fields for recording a stock adjustment. Registers itself under `controlKey` in the parent form.
 * Staff can only record decreases, so that is the only direction they are offered.
 */
@Component({
  selector: 'app-stock-adjust-form',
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
          <label hlmFieldLabel for="adjust-product">Product</label>
          <select hlmInput id="adjust-product" formControlName="productId">
            <option value="" disabled>Select a product</option>
            @for (product of _products(); track product.id) {
              <option [value]="product.id">
                {{ product.name }} ({{ product.sku }}) · {{ product.quantity }}
                in stock
              </option>
            }
          </select>
          <hlm-field-error validator="required">
            Product is required.
          </hlm-field-error>
        </div>
        <div class="grid grid-cols-2 gap-4">
          <div hlmField>
            <label hlmFieldLabel for="adjust-type">Type</label>
            <select hlmInput id="adjust-type" formControlName="type">
              @for (type of _types; track type) {
                <option [value]="type">{{ type }}</option>
              }
            </select>
          </div>
          <div hlmField>
            <label hlmFieldLabel for="adjust-quantity">Quantity</label>
            <input
              hlmInput
              id="adjust-quantity"
              type="number"
              step="1"
              formControlName="quantity" />
            <hlm-field-error validator="required">
              Quantity is required.
            </hlm-field-error>
            <hlm-field-error validator="min">
              Quantity must be at least 1.
            </hlm-field-error>
            <hlm-field-error validator="max">
              Quantity must not exceed 1000000.
            </hlm-field-error>
          </div>
        </div>
        <div hlmField>
          <label hlmFieldLabel for="adjust-reason">Reason</label>
          <input hlmInput id="adjust-reason" formControlName="reason" />
          <hlm-field-error validator="required">
            Reason is required.
          </hlm-field-error>
          <hlm-field-error validator="maxlength">
            Reason must not exceed 200 characters.
          </hlm-field-error>
        </div>
      </div>
    </fieldset>
  `,
  styles: '',
})
export class StockAdjustForm implements OnInit, OnDestroy {
  readonly #parent = inject(ControlContainer);
  readonly #fb = inject(NonNullableFormBuilder);
  readonly #productsService = inject(ProductsService);

  readonly controlKey = input.required<string>();

  readonly #productsQuery = injectQuery(() => ({
    queryKey: ['products'],
    queryFn: () => this.#productsService.getAllProducts(),
    initialData: [] as Product[],
  }));
  protected readonly _products = this.#productsQuery.data;

  protected readonly _types: StockMovementType[] = inject(AuthService).hasRole(
    'Admin',
  )
    ? ['Decrease', 'Increase']
    : ['Decrease'];

  protected readonly _form = this.#fb.group({
    productId: ['', [Validators.required]],
    type: ['Decrease' as StockMovementType, [Validators.required]],
    quantity: [
      1,
      [Validators.required, Validators.min(1), Validators.max(1_000_000)],
    ],
    reason: ['', [Validators.required, Validators.maxLength(200)]],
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
