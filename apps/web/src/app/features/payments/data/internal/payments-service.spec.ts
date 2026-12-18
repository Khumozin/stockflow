import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { Payment } from '../payment.model';
import { PaymentsService } from './payments-service';

const payment: Payment = {
  id: 'pay1',
  supplierId: 's1',
  supplierName: 'Acme',
  invoiceReference: 'INV-1',
  amount: 1250.5,
  status: 'PENDING',
  provider: 'Mock',
  redirectUrl: null,
  failureReason: null,
  createdByName: 'Thandi',
  createdAt: '2026-12-18T10:00:00Z',
  completedAt: null,
};

describe('PaymentsService', () => {
  let service: PaymentsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(PaymentsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should GET /payments and return the payments', async () => {
    const result = service.getAllPayments();
    const req = httpMock.expectOne('/payments');
    expect(req.request.method).toBe('GET');
    req.flush([payment]);
    expect(await result).toEqual([payment]);
  });

  it('should POST the new payment to /payments', async () => {
    const input = { supplierId: 's1', invoiceReference: 'INV-1', amount: 10 };
    const result = service.createPayment(input);
    const req = httpMock.expectOne('/payments');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(input);
    req.flush(payment);
    expect(await result).toEqual(payment);
  });

  it('should POST to /payments/{id}/refresh to re-check with the provider', async () => {
    const result = service.refreshPayment('pay1');
    const req = httpMock.expectOne('/payments/pay1/refresh');
    expect(req.request.method).toBe('POST');
    req.flush({ ...payment, status: 'SUCCEEDED' });
    expect((await result).status).toBe('SUCCEEDED');
  });

  it('should reject with the backend error message when the request fails', async () => {
    const result = service.createPayment({
      supplierId: 'missing',
      invoiceReference: 'INV-1',
      amount: 10,
    });
    httpMock
      .expectOne('/payments')
      .flush(
        { errorMessage: 'Supplier (missing) was not found.' },
        { status: 404, statusText: 'Not Found' },
      );
    await expect(result).rejects.toThrow('Supplier (missing) was not found.');
  });
});
