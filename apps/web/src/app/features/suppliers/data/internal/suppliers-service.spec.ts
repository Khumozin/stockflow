import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { Supplier, SupplierInput } from '../supplier.model';
import { SuppliersService } from './suppliers-service';

const mockSupplier: Supplier = {
  id: 'a1',
  name: 'Acme',
  contactName: 'Jane',
  email: 'jane@acme.co.za',
  phone: '123',
  address: '1 Main Rd',
  createdAt: '2026-12-01T08:30:00Z',
  updatedAt: '2026-12-02T09:45:00Z',
};

const mockInput: SupplierInput = {
  name: 'Acme',
  contactName: 'Jane',
  email: 'jane@acme.co.za',
  phone: '123',
  address: '',
};

describe('SuppliersService', () => {
  let service: SuppliersService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(SuppliersService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  describe('getAllSuppliers()', () => {
    it('should make a GET request to /suppliers and return the suppliers', async () => {
      const result = service.getAllSuppliers();
      const req = httpMock.expectOne('/suppliers');
      expect(req.request.method).toBe('GET');
      req.flush([mockSupplier]);
      expect(await result).toEqual([mockSupplier]);
    });

    it('should reject with the backend error message when the request fails', async () => {
      const result = service.getAllSuppliers();
      httpMock
        .expectOne('/suppliers')
        .flush(
          { errorMessage: 'A required service is unavailable.' },
          { status: 502, statusText: 'Bad Gateway' },
        );
      await expect(result).rejects.toThrow(
        'A required service is unavailable.',
      );
    });
  });

  describe('createSupplier()', () => {
    it('should make a POST request with the supplier body and return the new id', async () => {
      const result = service.createSupplier(mockInput);
      const req = httpMock.expectOne('/suppliers');
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(mockInput);
      req.flush({ id: 'new-id' });
      expect(await result).toEqual({ id: 'new-id' });
    });

    it('should reject with the validation message from the backend', async () => {
      const result = service.createSupplier(mockInput);
      httpMock
        .expectOne('/suppliers')
        .flush(
          { errorMessage: 'Validation failed.' },
          { status: 400, statusText: 'Bad Request' },
        );
      await expect(result).rejects.toThrow('Validation failed.');
    });
  });

  describe('updateSupplier()', () => {
    it('should make a PUT request to /suppliers/{id} with the supplier body', async () => {
      const result = service.updateSupplier('a1', mockInput);
      const req = httpMock.expectOne('/suppliers/a1');
      expect(req.request.method).toBe('PUT');
      expect(req.request.body).toEqual(mockInput);
      req.flush(null);
      await expect(result).resolves.toBeNull();
    });
  });
});
