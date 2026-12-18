import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { Dashboard } from '../dashboard.model';
import { DashboardService } from './dashboard-service';

const dashboard: Dashboard = {
  totalProducts: 3,
  totalSuppliers: 2,
  totalStockValue: 280,
  lowStockCount: 0,
  lowStockProducts: [],
  recentMovements: [],
  recentPayments: null,
};

describe('DashboardService', () => {
  let service: DashboardService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(DashboardService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should GET /dashboard and return it', async () => {
    const result = service.getDashboard();
    const req = httpMock.expectOne('/dashboard');
    expect(req.request.method).toBe('GET');
    req.flush(dashboard);
    expect(await result).toEqual(dashboard);
  });

  it('should reject with the backend error message when the request fails', async () => {
    const result = service.getDashboard();
    httpMock
      .expectOne('/dashboard')
      .flush(
        { errorMessage: 'Downstream service unavailable.' },
        { status: 502, statusText: 'Bad Gateway' },
      );
    await expect(result).rejects.toThrow('Downstream service unavailable.');
  });
});
