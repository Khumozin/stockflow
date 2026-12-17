import { Component, inject } from '@angular/core';
import { provideIcons } from '@ng-icons/core';
import {
  lucideImage,
  lucidePackage,
  lucidePencil,
  lucideTrash2,
} from '@ng-icons/lucide';
import { HlmDialogService } from '@stockflow/helm/dialog';
import { injectQuery } from '@tanstack/angular-query-experimental';
import { ColumnDef, flexRenderComponent } from '@tanstack/angular-table';
import { AuthService } from '../../core/auth/auth-service';
import { BaseEntityList } from '../../shared/base/base-entity-list';
import { ListFeatures } from '../../shared/base/table-features';
import {
  ActionDropdown,
  RowAction,
} from '../../shared/ui/data-table/action-dropdown';
import { DataTable } from '../../shared/ui/data-table/data-table';
import { SortHeaderButton } from '../../shared/ui/data-table/sort-header-button';
import { DialogData } from '../../shared/ui/dialog/dialog-data.model';
import { formatZar } from '../../shared/utils/format';
import { ProductsService } from './data/internal/products-service';
import { Product } from './data/product.model';
import ProductAdd from './ui/product-add';
import ProductDelete from './ui/product-delete';
import ProductEdit from './ui/product-edit';
import { ProductImage } from './ui/product-image';
import { StockBadge } from './ui/stock-badge';

@Component({
  selector: 'app-products',
  imports: [DataTable],
  providers: [
    provideIcons({ lucideImage, lucidePackage, lucidePencil, lucideTrash2 }),
  ],
  host: { class: 'block' },
  template: `
    <h1 class="mb-4 text-2xl font-semibold">Products</h1>
    @if (_query.error(); as error) {
      <p class="text-destructive mb-4" role="alert">{{ error.message }}</p>
    }
    <app-data-table
      [table]="table"
      filterLabel="Filter products…"
      [addLabel]="_isAdmin ? 'Add product' : null"
      emptyMessage="No products yet."
      (add)="openAdd()" />
  `,
  styles: '',
})
export default class Products extends BaseEntityList<Product> {
  readonly #productsService = inject(ProductsService);
  readonly #dialog = inject(HlmDialogService);
  protected readonly _isAdmin = inject(AuthService).hasRole('Admin');

  protected readonly _query = injectQuery(() => ({
    queryKey: ['products'],
    queryFn: () => this.#productsService.getAllProducts(),
    initialData: [] as Product[],
  }));

  protected override get data(): Product[] {
    return this._query.data();
  }

  protected override buildColumns(): ColumnDef<ListFeatures, Product>[] {
    const columns: ColumnDef<ListFeatures, Product>[] = [
      {
        id: 'image',
        header: '',
        enableSorting: false,
        enableHiding: false,
        cell: ({ row }) =>
          flexRenderComponent(ProductImage, {
            inputs: { name: row.original.name, url: row.original.imageUrl },
          }),
      },
      {
        accessorKey: 'name',
        header: ({ column }) =>
          flexRenderComponent(SortHeaderButton, {
            inputs: { title: 'Name', column },
          }),
      },
      {
        accessorKey: 'sku',
        header: ({ column }) =>
          flexRenderComponent(SortHeaderButton, {
            inputs: { title: 'SKU', column },
          }),
      },
      { accessorKey: 'supplierName', header: 'Supplier' },
      {
        accessorKey: 'unitPrice',
        header: ({ column }) =>
          flexRenderComponent(SortHeaderButton, {
            inputs: { title: 'Price', column },
          }),
        sortFn: 'basic',
        cell: ({ row }) => formatZar(row.original.unitPrice),
      },
      {
        accessorKey: 'quantity',
        header: ({ column }) =>
          flexRenderComponent(SortHeaderButton, {
            inputs: { title: 'Qty', column },
          }),
        sortFn: 'basic',
      },
      {
        id: 'stock',
        header: 'Stock level',
        enableSorting: false,
        cell: ({ row }) =>
          flexRenderComponent(StockBadge, {
            inputs: {
              quantity: row.original.quantity,
              reorderLevel: row.original.reorderLevel,
            },
          }),
      },
    ];

    if (this._isAdmin) {
      columns.push({
        id: 'actions',
        header: '',
        enableHiding: false,
        enableSorting: false,
        cell: ({ row }) => {
          const actions: RowAction[] = [
            { label: 'Edit', onSelect: () => this.openEdit(row.original) },
            {
              label: 'Delete',
              destructive: true,
              onSelect: () => this.openDelete(row.original),
            },
          ];
          return flexRenderComponent(ActionDropdown, { inputs: { actions } });
        },
      });
    }

    return columns;
  }

  protected openAdd(): void {
    this.#dialog.open(ProductAdd, {
      context: {
        title: 'Add product',
        description: 'Enter the product details and its opening stock.',
        icon: 'lucidePackage',
      } satisfies DialogData,
      contentClass: 'sm:max-w-xl',
    });
  }

  protected openEdit(product: Product): void {
    this.#dialog.open(ProductEdit, {
      context: {
        title: 'Edit product',
        description: `Update ${product.name}. Stock changes are made on the Inventory page.`,
        icon: 'lucidePencil',
        data: product,
      } satisfies DialogData<Product>,
      contentClass: 'sm:max-w-xl',
    });
  }

  protected openDelete(product: Product): void {
    this.#dialog.open(ProductDelete, {
      context: {
        title: 'Delete product',
        description: 'Please confirm you want to delete this product.',
        icon: 'lucideTrash2',
        data: product,
      } satisfies DialogData<Product>,
    });
  }
}
