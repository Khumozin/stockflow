import { Component, inject, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmSpinnerImports } from '@stockflow/helm/spinner';
import { toast } from 'ngx-sonner';
import { BaseAddDialog } from '../../../shared/ui/dialog/base-add-dialog';
import { Dialog } from '../../../shared/ui/dialog/dialog';
import { ProductsService } from '../data/internal/products-service';
import { ProductInput } from '../data/product.model';
import { ProductForm } from './product-form';
import { ProductImageUpload } from './product-image-upload';

@Component({
  selector: 'app-product-add',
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
        <app-product-form content [controlKey]="formKey" mode="create" />
        <app-product-image-upload
          content
          class="mt-4 block"
          (fileChange)="_imageFile.set($event)" />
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

  protected readonly _imageFile = signal<File | null>(null);

  protected async addFn(value: ProductInput): Promise<unknown> {
    const created = await this.#products.createProduct(value);
    const file = this._imageFile();
    if (file) {
      try {
        await this.#products.uploadProductImage(created.id, file);
      } catch (e) {
        // The product exists now, so report the image problem without failing the whole save.
        toast.warning(
          `The product was created, but its image could not be uploaded: ${e instanceof Error ? e.message : 'unknown error'}`,
        );
      }
    }
    return created;
  }

  protected invalidateKeys() {
    return [['products']];
  }
}
