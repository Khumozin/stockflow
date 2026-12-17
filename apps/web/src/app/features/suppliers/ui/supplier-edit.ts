import { Component, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmSpinnerImports } from '@stockflow/helm/spinner';
import { BaseEditDialog } from '../../../shared/ui/dialog/base-edit-dialog';
import { Dialog } from '../../../shared/ui/dialog/dialog';
import { SuppliersService } from '../data/internal/suppliers-service';
import { Supplier, SupplierInput } from '../data/supplier.model';
import { SupplierForm } from './supplier-form';

@Component({
  selector: 'app-supplier-edit',
  imports: [
    ReactiveFormsModule,
    HlmButtonImports,
    HlmSpinnerImports,
    Dialog,
    SupplierForm,
  ],
  template: `
    <form [formGroup]="_form" (ngSubmit)="submit()" novalidate>
      <app-dialog
        [title]="_context.title"
        [description]="_context.description"
        [icon]="_context.icon">
        <app-supplier-form
          content
          [controlKey]="formKey"
          [supplier]="_context.data" />
        <div actions class="flex gap-2">
          <button hlmBtn type="button" variant="outline" (click)="cancel()">
            Cancel
          </button>
          <button hlmBtn type="submit" [disabled]="isLoading()">
            @if (isLoading()) {
              <hlm-spinner />
            }
            Save changes
          </button>
        </div>
      </app-dialog>
    </form>
  `,
  styles: '',
})
export default class SupplierEdit extends BaseEditDialog<
  Supplier,
  SupplierInput
> {
  readonly #suppliers = inject(SuppliersService);

  protected readonly formKey = 'supplier';
  protected readonly entityName = 'supplier';

  protected editFn(entity: Supplier, value: SupplierInput): Promise<unknown> {
    return this.#suppliers.updateSupplier(entity.id, value);
  }

  protected invalidateKeys() {
    return [['suppliers']];
  }
}
