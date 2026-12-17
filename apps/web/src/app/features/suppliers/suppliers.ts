import { Component, inject } from '@angular/core';
import { provideIcons } from '@ng-icons/core';
import { lucidePencil, lucidePlus, lucideTruck } from '@ng-icons/lucide';
import { HlmDialogService } from '@stockflow/helm/dialog';
import { injectQuery } from '@tanstack/angular-query-experimental';
import { ColumnDef, flexRenderComponent } from '@tanstack/angular-table';
import { BaseEntityList } from '../../shared/base/base-entity-list';
import { ListFeatures } from '../../shared/base/table-features';
import { ActionDropdown } from '../../shared/ui/data-table/action-dropdown';
import { DataTable } from '../../shared/ui/data-table/data-table';
import { SortHeaderButton } from '../../shared/ui/data-table/sort-header-button';
import { DialogData } from '../../shared/ui/dialog/dialog-data.model';
import { SuppliersService } from './data/internal/suppliers-service';
import { Supplier } from './data/supplier.model';
import SupplierAdd from './ui/supplier-add';
import SupplierEdit from './ui/supplier-edit';

@Component({
  selector: 'app-suppliers',
  imports: [DataTable],
  providers: [provideIcons({ lucidePencil, lucidePlus, lucideTruck })],
  host: { class: 'block' },
  template: `
    <h1 class="mb-4 text-2xl font-semibold">Suppliers</h1>
    @if (_query.error(); as error) {
      <p class="text-destructive mb-4" role="alert">{{ error.message }}</p>
    }
    <app-data-table
      [table]="table"
      filterLabel="Filter suppliers…"
      addLabel="Add supplier"
      emptyMessage="No suppliers yet."
      (add)="openAdd()" />
  `,
  styles: '',
})
export default class Suppliers extends BaseEntityList<Supplier> {
  readonly #suppliersService = inject(SuppliersService);
  readonly #dialog = inject(HlmDialogService);

  protected readonly _query = injectQuery(() => ({
    queryKey: ['suppliers'],
    queryFn: () => this.#suppliersService.getAllSuppliers(),
    initialData: [] as Supplier[],
  }));

  protected override get data(): Supplier[] {
    return this._query.data();
  }

  protected override buildColumns(): ColumnDef<ListFeatures, Supplier>[] {
    return [
      {
        accessorKey: 'name',
        header: ({ column }) =>
          flexRenderComponent(SortHeaderButton, {
            inputs: { title: 'Name', column },
          }),
      },
      {
        accessorKey: 'contactName',
        header: ({ column }) =>
          flexRenderComponent(SortHeaderButton, {
            inputs: { title: 'Contact', column },
          }),
      },
      { accessorKey: 'email', header: 'Email' },
      { accessorKey: 'phone', header: 'Phone' },
      { accessorKey: 'address', header: 'Address' },
      {
        id: 'actions',
        enableHiding: false,
        enableSorting: false,
        header: '',
        cell: ({ row }) =>
          flexRenderComponent(ActionDropdown, {
            inputs: {
              actions: [
                { label: 'Edit', onSelect: () => this.openEdit(row.original) },
              ],
            },
          }),
      },
    ];
  }

  protected openAdd(): void {
    this.#dialog.open(SupplierAdd, {
      context: {
        title: 'Add supplier',
        description: 'Enter the supplier and contact details.',
        icon: 'lucideTruck',
      } satisfies DialogData,
      contentClass: 'sm:max-w-lg',
    });
  }

  protected openEdit(supplier: Supplier): void {
    this.#dialog.open(SupplierEdit, {
      context: {
        title: 'Edit supplier',
        description: `Update the details for ${supplier.name}.`,
        icon: 'lucidePencil',
        data: supplier,
      } satisfies DialogData<Supplier>,
      contentClass: 'sm:max-w-lg',
    });
  }
}
