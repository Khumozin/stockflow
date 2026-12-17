import { Component, computed, input, output } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  lucideChevronLeft,
  lucideChevronRight,
  lucideChevronsLeft,
  lucideChevronsRight,
  lucideColumns3,
  lucidePlus,
} from '@ng-icons/lucide';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmDropdownMenuImports } from '@stockflow/helm/dropdown-menu';
import { HlmInputImports } from '@stockflow/helm/input';
import { HlmTableImports } from '@stockflow/helm/table';
import { AngularTable, FlexRender, RowData } from '@tanstack/angular-table';
import { ListFeatures } from '../../base/table-features';

/** Shared list view: filter box, column menu, add button, table and pagination controls. */
@Component({
  selector: 'app-data-table',
  imports: [
    FlexRender,
    NgIcon,
    HlmButtonImports,
    HlmDropdownMenuImports,
    HlmInputImports,
    HlmTableImports,
  ],
  providers: [
    provideIcons({
      lucideChevronLeft,
      lucideChevronRight,
      lucideChevronsLeft,
      lucideChevronsRight,
      lucideColumns3,
      lucidePlus,
    }),
  ],
  host: { class: 'block space-y-4' },
  template: `
    <div class="flex flex-wrap items-center gap-2">
      <input
        hlmInput
        class="max-w-sm"
        type="search"
        [attr.aria-label]="filterLabel()"
        [placeholder]="filterLabel()"
        [value]="table().atoms.globalFilter.get() ?? ''"
        (input)="table().setGlobalFilter($any($event.target).value)" />
      <div class="ml-auto flex items-center gap-2">
        <button hlmBtn variant="outline" [hlmDropdownMenuTrigger]="columnsMenu">
          <ng-icon hlm name="lucideColumns3" size="sm" />
          Columns
        </button>
        @if (addLabel(); as label) {
          <button hlmBtn (click)="add.emit()">
            <ng-icon hlm name="lucidePlus" size="sm" />
            {{ label }}
          </button>
        }
      </div>
    </div>

    <ng-template #columnsMenu>
      <div hlmDropdownMenu class="w-48">
        @for (column of hideableColumns(); track column.id) {
          <button
            hlmDropdownMenuCheckbox
            [checked]="column.getIsVisible()"
            (triggered)="column.toggleVisibility()">
            <hlm-dropdown-menu-checkbox-indicator />
            <span class="capitalize">{{ column.id }}</span>
          </button>
        }
      </div>
    </ng-template>

    <div class="rounded-md border">
      <table hlmTable>
        <thead hlmTHead>
          @for (group of table().getHeaderGroups(); track group.id) {
            <tr hlmTr>
              @for (header of group.headers; track header.id) {
                <th hlmTh>
                  @if (!header.isPlaceholder) {
                    <ng-container *flexRenderHeader="header; let content">
                      {{ content }}
                    </ng-container>
                  }
                </th>
              }
            </tr>
          }
        </thead>
        <tbody hlmTBody>
          @for (row of table().getRowModel().rows; track row.id) {
            <tr hlmTr>
              @for (cell of row.getVisibleCells(); track cell.id) {
                <td hlmTd>
                  <ng-container *flexRenderCell="cell; let content">
                    {{ content }}
                  </ng-container>
                </td>
              }
            </tr>
          } @empty {
            <tr hlmTr>
              <td
                hlmTd
                [attr.colspan]="table().getAllLeafColumns().length"
                class="h-24 text-center">
                {{ emptyMessage() }}
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>

    <div class="flex flex-wrap items-center justify-between gap-2">
      <p class="text-muted-foreground text-sm">
        {{ table().getFilteredRowModel().rows.length }} row(s)
      </p>
      <div class="flex items-center gap-2">
        <label class="text-sm" for="page-size">Rows per page</label>
        <select
          id="page-size"
          hlmInput
          class="w-20"
          (change)="table().setPageSize(+$any($event.target).value)">
          @for (size of pageSizes(); track size) {
            <option
              [value]="size"
              [selected]="size === table().atoms.pagination.get().pageSize">
              {{ size }}
            </option>
          }
        </select>
        <span class="text-sm">
          Page {{ table().atoms.pagination.get().pageIndex + 1 }} of
          {{ table().getPageCount() || 1 }}
        </span>
        <button
          hlmBtn
          variant="outline"
          size="icon"
          aria-label="First page"
          [disabled]="!table().getCanPreviousPage()"
          (click)="table().firstPage()">
          <ng-icon hlm name="lucideChevronsLeft" size="sm" />
        </button>
        <button
          hlmBtn
          variant="outline"
          size="icon"
          aria-label="Previous page"
          [disabled]="!table().getCanPreviousPage()"
          (click)="table().previousPage()">
          <ng-icon hlm name="lucideChevronLeft" size="sm" />
        </button>
        <button
          hlmBtn
          variant="outline"
          size="icon"
          aria-label="Next page"
          [disabled]="!table().getCanNextPage()"
          (click)="table().nextPage()">
          <ng-icon hlm name="lucideChevronRight" size="sm" />
        </button>
        <button
          hlmBtn
          variant="outline"
          size="icon"
          aria-label="Last page"
          [disabled]="!table().getCanNextPage()"
          (click)="table().lastPage()">
          <ng-icon hlm name="lucideChevronsRight" size="sm" />
        </button>
      </div>
    </div>
  `,
  styles: '',
})
export class DataTable<T extends RowData> {
  readonly table = input.required<AngularTable<ListFeatures, T>>();
  readonly filterLabel = input('Filter…');
  readonly addLabel = input<string | null>('Add New');
  readonly emptyMessage = input('No results.');
  readonly pageSizes = input<readonly number[]>([5, 10, 20, 50]);
  readonly add = output<void>();

  protected readonly hideableColumns = computed(() =>
    this.table()
      .getAllLeafColumns()
      .filter(c => c.getCanHide()),
  );
}
