import { Component, inject, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmSpinnerImports } from '@stockflow/helm/spinner';
import { toast } from 'ngx-sonner';
import { BaseEditDialog } from '../../../shared/ui/dialog/base-edit-dialog';
import { Dialog } from '../../../shared/ui/dialog/dialog';
import { ProductsService } from '../data/internal/products-service';
import { Product, ProductUpdate } from '../data/product.model';
import { ProductForm } from './product-form';
import { ProductImageUpload } from './product-image-upload';

@Component({
  selector: 'app-product-edit',
  imports: [
    ReactiveFormsModule,
    HlmButtonImports,
    HlmSpinnerImports,
    Dialog,
    ProductForm,
    ProductImageUpload,
  ],
  template: `
    <form [formGroup]="_form" (ngSubmit)="submit()" novalidate>
      <app-dialog
        [title]="_context.title"
        [description]="_context.description"
        [icon]="_context.icon">
        <app-product-form
          content
          [controlKey]="formKey"
          mode="edit"
          [product]="_context.data" />
        <app-product-image-upload
          content
          class="mt-4 block"
          [currentUrl]="_context.data?.imageUrl ?? null"
          (fileChange)="_imageFile.set($event)" />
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
export default class ProductEdit extends BaseEditDialog<
  Product,
  ProductUpdate
> {
  readonly #products = inject(ProductsService);

  protected readonly formKey = 'product';
  protected readonly entityName = 'product';

  protected readonly _imageFile = signal<File | null>(null);

  protected async editFn(
    entity: Product,
    value: ProductUpdate,
  ): Promise<unknown> {
    await this.#products.updateProduct(entity.id, value);
    const file = this._imageFile();
    if (file) {
      try {
        await this.#products.uploadProductImage(entity.id, file);
      } catch (e) {
        toast.warning(
          `The product was updated, but its image could not be uploaded: ${e instanceof Error ? e.message : 'unknown error'}`,
        );
      }
    }
    return undefined;
  }

  protected invalidateKeys() {
    return [['products']];
  }
}
