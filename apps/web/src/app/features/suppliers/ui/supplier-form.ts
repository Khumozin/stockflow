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
import { Supplier } from '../data/supplier.model';

/** Supplier fields. Registers itself under `controlKey` in the parent form. */
@Component({
  selector: 'app-supplier-form',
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
          <label hlmFieldLabel for="supplier-name">Name</label>
          <input
            hlmInput
            id="supplier-name"
            formControlName="name"
            autocomplete="organization" />
          <hlm-field-error validator="required">
            Name is required.
          </hlm-field-error>
          <hlm-field-error validator="maxlength">
            Name must not exceed 100 characters.
          </hlm-field-error>
        </div>
        <div hlmField>
          <label hlmFieldLabel for="supplier-contact">Contact name</label>
          <input
            hlmInput
            id="supplier-contact"
            formControlName="contactName"
            autocomplete="name" />
          <hlm-field-error validator="required">
            Contact name is required.
          </hlm-field-error>
          <hlm-field-error validator="maxlength">
            Contact name must not exceed 100 characters.
          </hlm-field-error>
        </div>
        <div hlmField>
          <label hlmFieldLabel for="supplier-email">Email</label>
          <input
            hlmInput
            id="supplier-email"
            type="email"
            formControlName="email"
            autocomplete="email" />
          <hlm-field-error validator="required">
            Email is required.
          </hlm-field-error>
          <hlm-field-error validator="email">
            Email must be a valid email address.
          </hlm-field-error>
        </div>
        <div hlmField>
          <label hlmFieldLabel for="supplier-phone">Phone</label>
          <input
            hlmInput
            id="supplier-phone"
            type="tel"
            formControlName="phone"
            autocomplete="tel" />
          <hlm-field-error validator="required">
            Phone is required.
          </hlm-field-error>
          <hlm-field-error validator="maxlength">
            Phone must not exceed 30 characters.
          </hlm-field-error>
        </div>
        <div hlmField>
          <label hlmFieldLabel for="supplier-address">Address</label>
          <input
            hlmInput
            id="supplier-address"
            formControlName="address"
            autocomplete="street-address" />
          <hlm-field-error validator="maxlength">
            Address must not exceed 300 characters.
          </hlm-field-error>
        </div>
      </div>
    </fieldset>
  `,
  styles: '',
})
export class SupplierForm implements OnInit, OnDestroy {
  readonly #parent = inject(ControlContainer);
  readonly #fb = inject(NonNullableFormBuilder);

  readonly controlKey = input.required<string>();
  /** Existing supplier to prefill when editing. */
  readonly supplier = input<Supplier>();

  protected readonly _form = this.#fb.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    contactName: ['', [Validators.required, Validators.maxLength(100)]],
    email: [
      '',
      [Validators.required, Validators.email, Validators.maxLength(254)],
    ],
    phone: ['', [Validators.required, Validators.maxLength(30)]],
    address: ['', [Validators.maxLength(300)]],
  });

  ngOnInit(): void {
    const existing = this.supplier();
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
