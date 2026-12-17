import { Component, inject } from '@angular/core';
import { provideIcons } from '@ng-icons/core';
import { lucideBoxes } from '@ng-icons/lucide';
import { HlmDialogService } from '@stockflow/helm/dialog';
import { injectQuery } from '@tanstack/angular-query-experimental';
import { ColumnDef, flexRenderComponent } from '@tanstack/angular-table';
import { BaseEntityList } from '../../shared/base/base-entity-list';
import { ListFeatures } from '../../shared/base/table-features';
import { DataTable } from '../../shared/ui/data-table/data-table';
import { SortHeaderButton } from '../../shared/ui/data-table/sort-header-button';
import { DialogData } from '../../shared/ui/dialog/dialog-data.model';
import { formatDateTime } from '../../shared/utils/format';
import { InventoryService } from './data/internal/inventory-service';
import { StockMovement } from './data/stock-movement.model';
import StockAdjust from './ui/stock-adjust';

@Component({
  selector: 'app-inventory',
  imports: [DataTable],
  providers: [provideIcons({ lucideBoxes })],
  host: { class: 'block' },
  template: `
    <h1 class="mb-4 text-2xl font-semibold">Inventory</h1>
    @if (_query.error(); as error) {
      <p class="text-destructive mb-4" role="alert">{{ error.message }}</p>
    }
    <app-data-table
      [table]="table"
      filterLabel="Filter movements…"
      addLabel="Record movement"
      emptyMessage="No stock movements yet."
      (add)="openAdjust()" />
  `,
  styles: '',
})
export default class Inventory extends BaseEntityList<StockMovement> {
  readonly #inventory = inject(InventoryService);
  readonly #dialog = inject(HlmDialogService);

  protected readonly _query = injectQuery(() => ({
    queryKey: ['stock-movements'],
    queryFn: () => this.#inventory.getMovements(),
    initialData: [] as StockMovement[],
  }));

  protected override get data(): StockMovement[] {
    return this._query.data();
  }

  protected override buildColumns(): ColumnDef<ListFeatures, StockMovement>[] {
    return [
      {
        accessorKey: 'createdAt',
        header: ({ column }) =>
          flexRenderComponent(SortHeaderButton, {
            inputs: { title: 'When', column },
          }),
        cell: ({ row }) => formatDateTime(row.original.createdAt),
      },
      {
        accessorKey: 'productName',
        header: ({ column }) =>
          flexRenderComponent(SortHeaderButton, {
            inputs: { title: 'Product', column },
          }),
      },
      { accessorKey: 'sku', header: 'SKU' },
      {
        id: 'change',
        header: 'Change',
        enableSorting: false,
        cell: ({ row }) =>
          `${row.original.type === 'Increase' ? '+' : '−'}${row.original.quantity}`,
      },
      { accessorKey: 'quantityAfter', header: 'Stock after' },
      { accessorKey: 'reason', header: 'Reason' },
      { accessorKey: 'createdByName', header: 'By' },
    ];
  }

  protected openAdjust(): void {
    this.#dialog.open(StockAdjust, {
      context: {
        title: 'Record stock movement',
        description: 'Add or remove stock and say why.',
        icon: 'lucideBoxes',
      } satisfies DialogData,
      contentClass: 'sm:max-w-xl',
    });
  }
}
