import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  QueryClient,
  provideTanStackQuery,
} from '@tanstack/angular-query-experimental';
import { describe, expect, it, vi } from 'vitest';
import DashboardPage from './dashboard';
import { Dashboard } from './data/dashboard.model';
import { DashboardService } from './data/internal/dashboard-service';

const full: Dashboard = {
  totalProducts: 12,
  totalSuppliers: 4,
  totalStockValue: 1234.5,
  lowStockCount: 2,
  lowStockProducts: [
    {
      id: 'p1',
      name: 'Widget',
      sku: 'W-1',
      quantity: 0,
      reorderLevel: 5,
      supplierName: 'Acme',
    },
  ],
  recentMovements: [
    {
      id: 'm1',
      productId: 'p1',
      productName: 'Widget',
      sku: 'W-1',
      type: 'Decrease',
      quantity: 2,
      quantityAfter: 8,
      reason: 'Sold at till',
      createdByName: 'Thandi',
      createdAt: '2026-12-18T10:00:00Z',
    },
  ],
  recentPayments: [
    {
      id: 'pay1',
      supplierId: 's1',
      supplierName: 'Acme',
      invoiceReference: 'INV-1',
      amount: 500,
      status: 'SUCCEEDED',
      provider: 'Mock',
      redirectUrl: null,
      failureReason: null,
      createdByName: 'Thandi',
      createdAt: '2026-12-18T10:00:00Z',
      completedAt: null,
    },
  ],
};

describe('Dashboard', () => {
  let fixture: ComponentFixture<DashboardPage>;

  async function setup(data: Dashboard | Error): Promise<void> {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTanStackQuery(
          new QueryClient({ defaultOptions: { queries: { retry: false } } }),
        ),
        {
          provide: DashboardService,
          useValue: {
            getDashboard: vi.fn(() =>
              data instanceof Error
                ? Promise.reject(data)
                : Promise.resolve(data),
            ),
          },
        },
      ],
    });
    fixture = TestBed.createComponent(DashboardPage);
    await fixture.whenStable();
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(text()).not.toContain('Loading');
    });
  }

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';

  it('should show the totals and the stock value in rand', async () => {
    await setup(full);
    expect(text()).toContain('12');
    expect(text()).toContain('4');
    expect(text()).toMatch(/R\s*1\s?234,50/);
  });

  it('should list low-stock products, movements and payments', async () => {
    await setup(full);
    expect(text()).toContain('Widget');
    expect(text()).toContain('Acme');
    expect(text()).toContain('Sold at till');
    expect(text()).toContain('INV-1');
    expect(text()).toContain('Succeeded');
  });

  it('should hide the payments card for Staff', async () => {
    await setup({ ...full, recentPayments: null });
    expect(text()).not.toContain('Recent payments');
  });

  it('should show friendly empty states', async () => {
    await setup({
      ...full,
      lowStockCount: 0,
      lowStockProducts: [],
      recentMovements: [],
      recentPayments: [],
    });
    expect(text()).toContain('Nothing is running low.');
    expect(text()).toContain('No movements yet.');
    expect(text()).toContain('No payments yet.');
  });

  it('should show the error when loading fails', async () => {
    await setup(new Error('Downstream service unavailable.'));
    expect(text()).toContain('Downstream service unavailable.');
  });
});
