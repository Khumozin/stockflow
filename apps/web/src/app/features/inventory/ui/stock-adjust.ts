import { Component, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmSpinnerImports } from '@stockflow/helm/spinner';
import { BaseAddDialog } from '../../../shared/ui/dialog/base-add-dialog';
import { Dialog } from '../../../shared/ui/dialog/dialog';
import { InventoryService } from '../data/internal/inventory-service';
import { StockAdjustmentInput } from '../data/stock-movement.model';
import { StockAdjustForm } from './stock-adjust-form';

@Component({
  selector: 'app-stock-adjust',
  imports: [
    ReactiveFormsModule,
    HlmButtonImports,
    HlmSpinnerImports,
    Dialog,
    StockAdjustForm,
  ],
  template: `
    <form [formGroup]="_form" (ngSubmit)="submit()" novalidate>
      <app-dialog
        [title]="_context.title"
        [description]="_context.description"
        [icon]="_context.icon">
        <app-stock-adjust-form content [controlKey]="formKey" />
        <div actions class="flex gap-2">
          <button hlmBtn type="button" variant="outline" (click)="cancel()">
            Cancel
          </button>
          <button hlmBtn type="submit" [disabled]="isLoading()">
            @if (isLoading()) {
              <hlm-spinner />
            }
            Record movement
          </button>
        </div>
      </app-dialog>
    </form>
  `,
  styles: '',
})
export default class StockAdjust extends BaseAddDialog<StockAdjustmentInput> {
  readonly #inventory = inject(InventoryService);

  protected readonly formKey = 'adjustment';
  protected readonly entityName = 'stock movement';

  protected addFn(value: StockAdjustmentInput): Promise<unknown> {
    return this.#inventory.adjustStock(value);
  }

  protected invalidateKeys() {
    // Quantities on the products list change too.
    return [['stock-movements'], ['products']];
  }
}
