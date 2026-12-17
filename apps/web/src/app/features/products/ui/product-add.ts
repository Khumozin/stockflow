import { Component, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmSpinnerImports } from '@stockflow/helm/spinner';
import { BaseAddDialog } from '../../../shared/ui/dialog/base-add-dialog';
import { Dialog } from '../../../shared/ui/dialog/dialog';
import { ProductsService } from '../data/internal/products-service';
import { ProductInput } from '../data/product.model';
import { ProductForm } from './product-form';

@Component({
  selector: 'app-product-add',
  imports: [
    ReactiveFormsModule,
    HlmButtonImports,
    HlmSpinnerImports,
    Dialog,
    ProductForm,
  ],
  template: `
    <form [formGroup]="_form" (ngSubmit)="submit()" novalidate>
      <app-dialog
        [title]="_context.title"
        [description]="_context.description"
        [icon]="_context.icon">
        <app-product-form content [controlKey]="formKey" mode="create" />
        <div actions class="flex gap-2">
          <button hlmBtn type="button" variant="outline" (click)="cancel()">
            Cancel
          </button>
          <button hlmBtn type="submit" [disabled]="isLoading()">
            @if (isLoading()) {
              <hlm-spinner />
            }
            Add product
          </button>
        </div>
      </app-dialog>
    </form>
  `,
  styles: '',
})
export default class ProductAdd extends BaseAddDialog<ProductInput> {
  readonly #products = inject(ProductsService);

  protected readonly formKey = 'product';
  protected readonly entityName = 'product';

  protected addFn(value: ProductInput): Promise<unknown> {
    return this.#products.createProduct(value);
  }

  protected invalidateKeys() {
    return [['products']];
  }
}
