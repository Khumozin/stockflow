import {
  Directive,
  inject,
  Injector,
  runInInjectionContext,
  signal,
  untracked,
} from '@angular/core';
import {
  AngularTable,
  ColumnDef,
  ColumnVisibilityState,
  injectTable,
  PaginationState,
  RowData,
  SortingState,
} from '@tanstack/angular-table';
import { TABLE_PAGINATION } from '../constants/table.constants';
import { ListFeatures, listFeatures } from './table-features';

/**
 * Base for list pages. It owns sorting, filtering, pagination and column visibility and builds
 * the table lazily, so subclasses can define their query and columns as field initialisers.
 */
@Directive()
export abstract class BaseEntityList<T extends RowData> {
  readonly #injector = inject(Injector);
  #table?: AngularTable<ListFeatures, T>;
  #columns?: ColumnDef<ListFeatures, T>[];

  protected readonly _sorting = signal<SortingState>([]);
  protected readonly _globalFilter = signal('');
  protected readonly _columnVisibility = signal<ColumnVisibilityState>({});
  protected readonly _pagination = signal<PaginationState>({
    pageIndex: 0,
    pageSize: TABLE_PAGINATION.defaultPageSize,
  });
  protected readonly _pageSizes = TABLE_PAGINATION.pageSizes;

  /** Rows to display. Backed by TanStack Query in subclasses. */
  protected abstract get data(): T[];

  /** Column definitions. Called once. */
  protected abstract buildColumns(): ColumnDef<ListFeatures, T>[];

  protected get table(): AngularTable<ListFeatures, T> {
    this.#columns ??= this.buildColumns();
    const columns = this.#columns;
    this.#table ??= untracked(() =>
      runInInjectionContext(this.#injector, () =>
        injectTable<ListFeatures, T>(() => ({
          features: listFeatures,
          columns,
          data: this.data,
          state: {
            sorting: this._sorting(),
            globalFilter: this._globalFilter(),
            columnVisibility: this._columnVisibility(),
            pagination: this._pagination(),
          },
          onSortingChange: u =>
            typeof u === 'function'
              ? this._sorting.update(u)
              : this._sorting.set(u),
          onGlobalFilterChange: u =>
            typeof u === 'function'
              ? this._globalFilter.update(u)
              : this._globalFilter.set(u),
          onColumnVisibilityChange: u =>
            typeof u === 'function'
              ? this._columnVisibility.update(u)
              : this._columnVisibility.set(u),
          onPaginationChange: u =>
            typeof u === 'function'
              ? this._pagination.update(u)
              : this._pagination.set(u),
          globalFilterFn: 'includesString',
        })),
      ),
    );
    return this.#table;
  }
}
