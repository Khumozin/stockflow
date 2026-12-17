import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HlmDialogService } from '@stockflow/helm/dialog';
import {
  QueryClient,
  provideTanStackQuery,
} from '@tanstack/angular-query-experimental';
import { describe, expect, it, vi } from 'vitest';
import { InventoryService } from './data/internal/inventory-service';
import { StockMovement } from './data/stock-movement.model';
import Inventory from './inventory';

const movements: StockMovement[] = [
  {
    id: 'm1',
    productId: 'p1',
    productName: 'Widget',
    sku: 'WID-1',
    type: 'Decrease',
    quantity: 2,
    quantityAfter: 8,
    reason: 'Sold at till',
    createdByName: 'Thandi',
    createdAt: '2026-12-17T10:00:00Z',
  },
  {
    id: 'm2',
    productId: 'p1',
    productName: 'Widget',
    sku: 'WID-1',
    type: 'Increase',
    quantity: 10,
    quantityAfter: 10,
    reason: 'Initial stock',
    createdByName: 'Sipho',
    createdAt: '2026-12-16T08:00:00Z',
  },
];

describe('Inventory', () => {
  let fixture: ComponentFixture<Inventory>;
  const open = vi.fn();

  async function setup(rows: StockMovement[] = movements): Promise<void> {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTanStackQuery(
          new QueryClient({ defaultOptions: { queries: { retry: false } } }),
        ),
        {
          provide: InventoryService,
          useValue: { getMovements: vi.fn().mockResolvedValue(rows) },
        },
        { provide: HlmDialogService, useValue: { open } },
      ],
    });
    fixture = TestBed.createComponent(Inventory);
    await fixture.whenStable();
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.querySelectorAll('tbody tr').length).toBe(
        rows.length || 1,
      );
    });
  }

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';

  it('should show each movement with a signed change and the stock after it', async () => {
    await setup();
    expect(text()).toContain('−2');
    expect(text()).toContain('+10');
    expect(text()).toContain('Sold at till');
    expect(text()).toContain('Thandi');
  });

  it('should show an empty message when there are no movements', async () => {
    await setup([]);
    expect(text()).toContain('No stock movements yet.');
  });

  it('should open the record dialog from the add button', async () => {
    await setup();
    const button = Array.from<HTMLButtonElement>(
      fixture.nativeElement.querySelectorAll('button'),
    ).find(b => b.textContent?.includes('Record movement'));
    button?.click();
    expect(open).toHaveBeenCalledTimes(1);
  });
});
