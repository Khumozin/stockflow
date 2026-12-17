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
import { Product } from '../data/product.model';

/**
 * Product fields. Registers itself under `controlKey` in the parent form.
 * In `edit` mode the SKU and quantity controls are left out: they cannot change after creation.
 */
@Component({
  selector: 'app-product-form',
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
          <label hlmFieldLabel for="product-name">Name</label>
          <input hlmInput id="product-name" formControlName="name" />
          <hlm-field-error validator="required">
            Name is required.
          </hlm-field-error>
          <hlm-field-error validator="maxlength">
            Name must not exceed 100 characters.
          </hlm-field-error>
        </div>
        @if (mode() === 'create') {
          <div hlmField>
            <label hlmFieldLabel for="product-sku">SKU</label>
            <input hlmInput id="product-sku" formControlName="sku" />
            <hlm-field-error validator="required">
              SKU is required.
            </hlm-field-error>
            <hlm-field-error validator="maxlength">
              SKU must not exceed 40 characters.
            </hlm-field-error>
            <hlm-field-error validator="pattern">
              SKU may only contain letters, numbers, dots, dashes and
              underscores.
            </hlm-field-error>
          </div>
        }
        <div hlmField>
          <label hlmFieldLabel for="product-description">Description</label>
          <input
            hlmInput
            id="product-description"
            formControlName="description" />
          <hlm-field-error validator="maxlength">
            Description must not exceed 500 characters.
          </hlm-field-error>
        </div>
        <div class="grid grid-cols-2 gap-4">
          <div hlmField>
            <label hlmFieldLabel for="product-price">Unit price (ZAR)</label>
            <input
              hlmInput
              id="product-price"
              type="number"
              step="0.01"
              formControlName="unitPrice" />
            <hlm-field-error validator="required">
              Unit price is required.
            </hlm-field-error>
            <hlm-field-error validator="min">
              Unit price must not be negative.
            </hlm-field-error>
          </div>
          @if (mode() === 'create') {
            <div hlmField>
              <label hlmFieldLabel for="product-quantity">
                Opening quantity
              </label>
              <input
                hlmInput
                id="product-quantity"
                type="number"
                step="1"
                formControlName="quantity" />
              <hlm-field-error validator="required">
                Quantity is required.
              </hlm-field-error>
              <hlm-field-error validator="min">
                Quantity must not be negative.
              </hlm-field-error>
            </div>
          }
          <div hlmField>
            <label hlmFieldLabel for="product-reorder">Reorder level</label>
            <input
              hlmInput
              id="product-reorder"
              type="number"
              step="1"
              formControlName="reorderLevel" />
            <hlm-field-error validator="required">
              Reorder level is required.
            </hlm-field-error>
            <hlm-field-error validator="min">
              Reorder level must not be negative.
            </hlm-field-error>
          </div>
        </div>
        <div hlmField>
          <label hlmFieldLabel for="product-supplier">Supplier</label>
          <select hlmInput id="product-supplier" formControlName="supplierId">
            <option value="" disabled>Select a supplier</option>
            @for (supplier of _suppliers(); track supplier.id) {
              <option [value]="supplier.id">{{ supplier.name }}</option>
            }
          </select>
          <hlm-field-error validator="required">
            Supplier is required.
          </hlm-field-error>
        </div>
      </div>
    </fieldset>
  `,
  styles: '',
})
export class ProductForm implements OnInit, OnDestroy {
  readonly #parent = inject(ControlContainer);
  readonly #fb = inject(NonNullableFormBuilder);
  readonly #suppliersService = inject(SuppliersService);

  readonly controlKey = input.required<string>();
  readonly mode = input<'create' | 'edit'>('create');
  /** Existing product to prefill when editing. */
  readonly product = input<Product>();

  readonly #suppliersQuery = injectQuery(() => ({
    queryKey: ['suppliers'],
    queryFn: () => this.#suppliersService.getAllSuppliers(),
    initialData: [] as Supplier[],
  }));
  protected readonly _suppliers = this.#suppliersQuery.data;

  protected readonly _form = this.#fb.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    sku: [
      '',
      [
        Validators.required,
        Validators.maxLength(40),
        Validators.pattern(/^[A-Za-z0-9._-]+$/),
      ],
    ],
    description: ['', [Validators.maxLength(500)]],
    unitPrice: [0, [Validators.required, Validators.min(0)]],
    quantity: [0, [Validators.required, Validators.min(0)]],
    reorderLevel: [0, [Validators.required, Validators.min(0)]],
    supplierId: ['', [Validators.required]],
  });

  ngOnInit(): void {
    if (this.mode() === 'edit') {
      // These controls are not editable after creation, so they are not part of the edit form.
      (this._form as FormGroup).removeControl('sku');
      (this._form as FormGroup).removeControl('quantity');
    }
    const existing = this.product();
    if (existing) {
      this._form.patchValue(existing);
    }
    (this.#parent.control as FormGroup).addControl(
      this.controlKey(),
      this._form,
    );
  }

  ngOnDestroy(): void {
    (this.#parent.control as FormGroup).removeControl(this.controlKey());
  }
}
