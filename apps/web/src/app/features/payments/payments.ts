import { Component, inject } from '@angular/core';
import { provideIcons } from '@ng-icons/core';
import { lucideBanknote } from '@ng-icons/lucide';
import { HlmDialogService } from '@stockflow/helm/dialog';
import { injectQuery } from '@tanstack/angular-query-experimental';
import { ColumnDef, flexRenderComponent } from '@tanstack/angular-table';
import { toast } from 'ngx-sonner';
import { BaseEntityList } from '../../shared/base/base-entity-list';
import { ListFeatures } from '../../shared/base/table-features';
import {
  ActionDropdown,
  RowAction,
} from '../../shared/ui/data-table/action-dropdown';
import { DataTable } from '../../shared/ui/data-table/data-table';
import { SortHeaderButton } from '../../shared/ui/data-table/sort-header-button';
import { DialogData } from '../../shared/ui/dialog/dialog-data.model';
import { formatDateTime, formatZar } from '../../shared/utils/format';
import { PaymentsService } from './data/internal/payments-service';
import { Payment } from './data/payment.model';
import PaymentAdd from './ui/payment-add';
import { PaymentStatusBadge } from './ui/payment-status';

/** How often pending payments are re-checked with the provider. */
const PENDING_POLL_MS = 5000;

@Component({
  selector: 'app-payments',
  imports: [DataTable],
  providers: [provideIcons({ lucideBanknote })],
  host: { class: 'block' },
  template: `
    <h1 class="mb-4 text-2xl font-semibold">Payments</h1>
    @if (_hasMock()) {
      <p
        class="bg-muted text-muted-foreground mb-4 rounded-md p-3 text-sm"
        role="status">
        Payments marked Mock are simulated. No money moves and nothing is sent
        to a bank.
      </p>
    }
    @if (_query.error(); as error) {
      <p class="text-destructive mb-4" role="alert">{{ error.message }}</p>
    }
    <app-data-table
      [table]="table"
      filterLabel="Filter payments…"
      addLabel="New payment"
      emptyMessage="No payments yet."
      (add)="openAdd()" />
  `,
  styles: '',
})
export default class Payments extends BaseEntityList<Payment> {
  readonly #payments = inject(PaymentsService);
  readonly #dialog = inject(HlmDialogService);

  protected readonly _query = injectQuery(() => ({
    queryKey: ['payments'],
    queryFn: () => this.#loadAndVerify(),
    initialData: [] as Payment[],
    // Keep re-checking while anything is pending, then stop.
    refetchInterval: (query: { state: { data: Payment[] | undefined } }) =>
      query.state.data?.some(p => p.status === 'PENDING')
        ? PENDING_POLL_MS
        : false,
  }));

  protected readonly _hasMock = () =>
    this._query.data().some(p => p.provider === 'Mock');

  protected override get data(): Payment[] {
    return this._query.data();
  }

  /**
   * Loads the history, then asks the backend to verify each pending payment with the provider and
   * reloads if any of them settled. Status always comes from the provider, never from the browser.
   */
  async #loadAndVerify(): Promise<Payment[]> {
    const payments = await this.#payments.getAllPayments();
    const pending = payments.filter(p => p.status === 'PENDING');
    if (pending.length === 0) {
      return payments;
    }
    const checked = await Promise.allSettled(
      pending.map(p => this.#payments.refreshPayment(p.id)),
    );
    const settled = checked.some(
      r => r.status === 'fulfilled' && r.value.status !== 'PENDING',
    );
    return settled ? this.#payments.getAllPayments() : payments;
  }

  protected override buildColumns(): ColumnDef<ListFeatures, Payment>[] {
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
        accessorKey: 'supplierName',
        header: ({ column }) =>
          flexRenderComponent(SortHeaderButton, {
            inputs: { title: 'Supplier', column },
          }),
      },
      { accessorKey: 'invoiceReference', header: 'Invoice' },
      {
        accessorKey: 'amount',
        header: ({ column }) =>
          flexRenderComponent(SortHeaderButton, {
            inputs: { title: 'Amount', column },
          }),
        sortFn: 'basic',
        cell: ({ row }) => formatZar(row.original.amount),
      },
      {
        accessorKey: 'status',
        header: 'Status',
        cell: ({ row }) =>
          flexRenderComponent(PaymentStatusBadge, {
            inputs: { status: row.original.status },
          }),
      },
      { accessorKey: 'provider', header: 'Provider' },
      {
        id: 'details',
        header: 'Details',
        enableSorting: false,
        cell: ({ row }) => row.original.failureReason ?? '',
      },
      { accessorKey: 'createdByName', header: 'By' },
      {
        id: 'actions',
        header: '',
        enableHiding: false,
        enableSorting: false,
        cell: ({ row }) => {
          const payment = row.original;
          const actions: RowAction[] = [];
          if (payment.status === 'PENDING' && payment.redirectUrl) {
            actions.push({
              label: 'Approve at bank',
              onSelect: () => this.#approve(payment),
            });
          }
          if (payment.status === 'PENDING') {
            actions.push({
              label: 'Check status',
              onSelect: () => void this.#check(payment),
            });
          }
          return actions.length
            ? flexRenderComponent(ActionDropdown, { inputs: { actions } })
            : '';
        },
      },
    ];
  }

  protected openAdd(): void {
    this.#dialog.open(PaymentAdd, {
      context: {
        title: 'New payment',
        description: 'Pay a supplier invoice.',
        icon: 'lucideBanknote',
      } satisfies DialogData,
      contentClass: 'sm:max-w-xl',
    });
  }

  #approve(payment: Payment): void {
    if (payment.redirectUrl) {
      window.open(payment.redirectUrl, '_blank', 'noopener,noreferrer');
    }
  }

  async #check(payment: Payment): Promise<void> {
    try {
      const result = await this.#payments.refreshPayment(payment.id);
      await this._query.refetch();
      toast.info(
        `Payment ${result.invoiceReference} is ${result.status.toLowerCase()}.`,
      );
    } catch (e) {
      toast.error(
        e instanceof Error ? e.message : 'Could not check the payment.',
      );
    }
  }
}
