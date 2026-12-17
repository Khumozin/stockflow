import { Component, inject } from '@angular/core';
import { BrnDialogRef, injectBrnDialogContext } from '@spartan-ng/brain/dialog';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmSpinnerImports } from '@stockflow/helm/spinner';
import {
  injectMutation,
  injectQueryClient,
} from '@tanstack/angular-query-experimental';
import { toast } from 'ngx-sonner';
import { Dialog } from '../../../shared/ui/dialog/dialog';
import { DialogData } from '../../../shared/ui/dialog/dialog-data.model';
import { ProductsService } from '../data/internal/products-service';
import { Product } from '../data/product.model';

@Component({
  selector: 'app-product-delete',
  imports: [HlmButtonImports, HlmSpinnerImports, Dialog],
  template: `
    <app-dialog
      [title]="_context.title"
      [description]="_context.description"
      [icon]="_context.icon">
      <p content>
        <strong>{{ _context.data?.name }}</strong>
        ({{ _context.data?.sku }}) and its image will be permanently removed.
        This cannot be undone.
      </p>
      <div actions class="flex gap-2">
        <button
          hlmBtn
          type="button"
          variant="outline"
          (click)="_dialogRef.close(false)">
          Cancel
        </button>
        <button
          hlmBtn
          type="button"
          variant="destructive"
          [disabled]="_mutation.isPending()"
          (click)="confirm()">
          @if (_mutation.isPending()) {
            <hlm-spinner />
          }
          Delete product
        </button>
      </div>
    </app-dialog>
  `,
  styles: '',
})
export default class ProductDelete {
  readonly #products = inject(ProductsService);
  readonly #queryClient = injectQueryClient();
  protected readonly _dialogRef = inject<BrnDialogRef<boolean>>(BrnDialogRef);
  protected readonly _context = injectBrnDialogContext<DialogData<Product>>();

  protected readonly _mutation = injectMutation(() => ({
    mutationFn: (id: string) => this.#products.deleteProduct(id),
    onSuccess: async () => {
      await this.#queryClient.invalidateQueries({ queryKey: ['products'] });
      toast.success('The product was deleted successfully.');
      this._dialogRef.close(true);
    },
    onError: (error: Error) => toast.error(error.message),
  }));

  protected confirm(): void {
    const product = this._context.data;
    if (product) {
      this._mutation.mutate(product.id);
    }
  }
}
