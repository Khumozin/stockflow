import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { StockMovement } from '../stock-movement.model';
import { InventoryService } from './inventory-service';

const movement: StockMovement = {
  id: 'm1',
  productId: 'p1',
  productName: 'Widget',
  sku: 'WID-1',
  type: 'Decrease',
  quantity: 2,
  quantityAfter: 8,
  reason: 'Sold',
  createdByName: 'Thandi',
  createdAt: '2026-12-17T10:00:00Z',
};

describe('InventoryService', () => {
  let service: InventoryService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(InventoryService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should GET /stock-movements and return the movements', async () => {
    const result = service.getMovements();
    const req = httpMock.expectOne('/stock-movements');
    expect(req.request.method).toBe('GET');
    req.flush([movement]);
    expect(await result).toEqual([movement]);
  });

  it('should POST the adjustment to the product without repeating the id in the body', async () => {
    const result = service.adjustStock({
      productId: 'p1',
      type: 'Decrease',
      quantity: 2,
      reason: 'Sold',
    });
    const req = httpMock.expectOne('/products/p1/stock-adjustments');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({
      type: 'Decrease',
      quantity: 2,
      reason: 'Sold',
    });
    req.flush(movement);
    expect(await result).toEqual(movement);
  });

  it('should reject with the backend error message when the adjustment fails', async () => {
    const result = service.adjustStock({
      productId: 'p1',
      type: 'Decrease',
      quantity: 99,
      reason: 'Sold',
    });
    httpMock
      .expectOne('/products/p1/stock-adjustments')
      .flush(
        { errorMessage: 'Cannot remove 99 units: only 10 in stock.' },
        { status: 400, statusText: 'Bad Request' },
      );
    await expect(result).rejects.toThrow(
      'Cannot remove 99 units: only 10 in stock.',
    );
  });
});
