import { Component, computed, inject } from '@angular/core';
import { provideIcons } from '@ng-icons/core';
import {
  lucideBanknote,
  lucideBoxes,
  lucidePackage,
  lucideTriangleAlert,
  lucideTruck,
} from '@ng-icons/lucide';
import { HlmCardImports } from '@stockflow/helm/card';
import { injectQuery } from '@tanstack/angular-query-experimental';
import { formatDateTime, formatZar } from '../../shared/utils/format';
import { PaymentStatusBadge } from '../payments/ui/payment-status';
import { DashboardService } from './data/internal/dashboard-service';
import { StatTile } from './ui/stat-tile';

@Component({
  selector: 'app-dashboard',
  imports: [HlmCardImports, PaymentStatusBadge, StatTile],
  providers: [
    provideIcons({
      lucideBanknote,
      lucideBoxes,
      lucidePackage,
      lucideTriangleAlert,
      lucideTruck,
    }),
  ],
  host: { class: 'block' },
  template: `
    <h1 class="mb-4 text-2xl font-semibold">Dashboard</h1>
    @if (_query.error(); as error) {
      <p class="text-destructive mb-4" role="alert">{{ error.message }}</p>
    }
    @if (_query.data(); as d) {
      <div class="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <app-stat-tile
          label="Total products"
          [value]="'' + d.totalProducts"
          icon="lucidePackage" />
        <app-stat-tile
          label="Total suppliers"
          [value]="'' + d.totalSuppliers"
          icon="lucideTruck" />
        <app-stat-tile
          label="Stock value"
          [value]="_stockValue()"
          hint="Unit price × quantity"
          icon="lucideBanknote" />
        <app-stat-tile
          label="Low stock"
          [value]="'' + d.lowStockCount"
          hint="At or below reorder level"
          icon="lucideTriangleAlert" />
      </div>

      <div class="mt-4 grid gap-4 lg:grid-cols-2">
        <section hlmCard>
          <div hlmCardHeader>
            <h2 hlmCardTitle>Low-stock products</h2>
            <p hlmCardDescription>Lowest stock first.</p>
          </div>
          <div hlmCardContent>
            @for (p of d.lowStockProducts; track p.id) {
              <div
                class="flex items-center justify-between border-b py-2 last:border-0">
                <div>
                  <p class="font-medium">{{ p.name }}</p>
                  <p class="text-muted-foreground text-xs">
                    {{ p.sku }} · {{ p.supplierName }}
                  </p>
                </div>
                <p class="text-sm">
                  <span [class.text-destructive]="p.quantity === 0">
                    {{ p.quantity }}
                  </span>
                  / {{ p.reorderLevel }}
                </p>
              </div>
            } @empty {
              <p class="text-muted-foreground text-sm">
                Nothing is running low.
              </p>
            }
          </div>
        </section>

        <section hlmCard>
          <div hlmCardHeader>
            <h2 hlmCardTitle>Recent stock movements</h2>
          </div>
          <div hlmCardContent>
            @for (m of d.recentMovements; track m.id) {
              <div
                class="flex items-center justify-between border-b py-2 last:border-0">
                <div>
                  <p class="font-medium">{{ m.productName }}</p>
                  <p class="text-muted-foreground text-xs">
                    {{ m.reason }} · {{ m.createdByName }} ·
                    {{ _time(m.createdAt) }}
                  </p>
                </div>
                <p class="text-sm font-medium">
                  {{ m.type === 'Increase' ? '+' : '−' }}{{ m.quantity }}
                </p>
              </div>
            } @empty {
              <p class="text-muted-foreground text-sm">No movements yet.</p>
            }
          </div>
        </section>
      </div>

      @if (d.recentPayments; as payments) {
        <section hlmCard class="mt-4">
          <div hlmCardHeader>
            <h2 hlmCardTitle>Recent payments</h2>
          </div>
          <div hlmCardContent>
            @for (p of payments; track p.id) {
              <div
                class="flex items-center justify-between border-b py-2 last:border-0">
                <div>
                  <p class="font-medium">{{ p.supplierName }}</p>
                  <p class="text-muted-foreground text-xs">
                    {{ p.invoiceReference }} · {{ _time(p.createdAt) }}
                  </p>
                </div>
                <div class="flex items-center gap-3">
                  <span class="text-sm">{{ _money(p.amount) }}</span>
                  <app-payment-status [status]="p.status" />
                </div>
              </div>
            } @empty {
              <p class="text-muted-foreground text-sm">No payments yet.</p>
            }
          </div>
        </section>
      }
    } @else if (_query.isPending()) {
      <p class="text-muted-foreground" role="status">Loading…</p>
    }
  `,
  styles: '',
})
export default class Dashboard {
  readonly #dashboard = inject(DashboardService);

  protected readonly _query = injectQuery(() => ({
    queryKey: ['dashboard'],
    queryFn: () => this.#dashboard.getDashboard(),
  }));

  protected readonly _stockValue = computed(() =>
    formatZar(this._query.data()?.totalStockValue ?? 0),
  );
  protected readonly _money = formatZar;
  protected readonly _time = formatDateTime;
}
