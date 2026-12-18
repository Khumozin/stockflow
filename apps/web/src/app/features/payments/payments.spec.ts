import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HlmDialogService } from '@stockflow/helm/dialog';
import {
  QueryClient,
  provideTanStackQuery,
} from '@tanstack/angular-query-experimental';
import { describe, expect, it, vi } from 'vitest';
import { PaymentsService } from './data/internal/payments-service';
import { Payment } from './data/payment.model';
import Payments from './payments';

const base: Payment = {
  id: 'p1',
  supplierId: 's1',
  supplierName: 'Acme',
  invoiceReference: 'INV-1',
  amount: 1234.5,
  status: 'SUCCEEDED',
  provider: 'Mock',
  redirectUrl: null,
  failureReason: null,
  createdByName: 'Thandi',
  createdAt: '2026-12-18T10:00:00Z',
  completedAt: '2026-12-18T10:00:05Z',
};

describe('Payments', () => {
  let fixture: ComponentFixture<Payments>;

  async function setup(
    payments: Payment[],
    refreshPayment = vi.fn(),
  ): Promise<{
    getAllPayments: ReturnType<typeof vi.fn>;
    refreshPayment: typeof refreshPayment;
  }> {
    const getAllPayments = vi.fn().mockResolvedValue(payments);
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTanStackQuery(
          new QueryClient({ defaultOptions: { queries: { retry: false } } }),
        ),
        {
          provide: PaymentsService,
          useValue: { getAllPayments, refreshPayment },
        },
        { provide: HlmDialogService, useValue: { open: vi.fn() } },
      ],
    });
    fixture = TestBed.createComponent(Payments);
    await fixture.whenStable();
    await vi.waitFor(() => {
      fixture.detectChanges();
      // A lone payment row looks the same as the empty-state row by count, so wait for real content.
      expect(text()).toContain(payments.length ? 'Acme' : 'No payments yet.');
    });
    return { getAllPayments, refreshPayment };
  }

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';

  it('should show amount in rand, status labels and provider', async () => {
    await setup([
      base,
      {
        ...base,
        id: 'p2',
        status: 'FAILED',
        failureReason: 'Insufficient funds',
      },
    ]);
    expect(text()).toMatch(/R\s*1\s?234,50/);
    expect(text()).toContain('Succeeded');
    expect(text()).toContain('Failed');
    expect(text()).toContain('Insufficient funds');
    expect(text()).toContain('Mock');
  });

  it('should warn that Mock payments are simulated', async () => {
    await setup([base]);
    expect(text()).toContain('simulated');
  });

  it('should not show the simulated warning for real Stitch payments', async () => {
    await setup([{ ...base, provider: 'Stitch' }]);
    expect(text()).not.toContain('simulated');
  });

  it('should verify pending payments with the backend and reload when one settled', async () => {
    const pending: Payment = { ...base, id: 'p3', status: 'PENDING' };
    const refreshPayment = vi
      .fn()
      .mockResolvedValue({ ...pending, status: 'SUCCEEDED' });
    const getAllPayments = vi
      .fn()
      .mockResolvedValueOnce([pending])
      .mockResolvedValue([{ ...pending, status: 'SUCCEEDED' }]);
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTanStackQuery(
          new QueryClient({ defaultOptions: { queries: { retry: false } } }),
        ),
        {
          provide: PaymentsService,
          useValue: { getAllPayments, refreshPayment },
        },
        { provide: HlmDialogService, useValue: { open: vi.fn() } },
      ],
    });
    fixture = TestBed.createComponent(Payments);
    await fixture.whenStable();

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(refreshPayment).toHaveBeenCalledWith('p3');
      expect(text()).toContain('Succeeded');
    });
    expect(getAllPayments).toHaveBeenCalledTimes(2);
  });

  it('should not call refresh when nothing is pending', async () => {
    const { refreshPayment } = await setup([base]);
    expect(refreshPayment).not.toHaveBeenCalled();
  });
});
