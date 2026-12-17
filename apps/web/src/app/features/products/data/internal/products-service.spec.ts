import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { Product, ProductInput, ProductUpdate } from '../product.model';
import { ProductsService } from './products-service';

const mockProduct: Product = {
  id: 'p1',
  name: 'Widget',
  sku: 'WID-1',
  description: '',
  unitPrice: 19.99,
  quantity: 10,
  reorderLevel: 5,
  supplierId: 's1',
  supplierName: 'Acme',
  imageUrl: null,
  createdAt: '2026-12-01T08:00:00Z',
  updatedAt: '2026-12-01T08:00:00Z',
};

const mockInput: ProductInput = {
  name: 'Widget',
  sku: 'WID-1',
  description: '',
  unitPrice: 19.99,
  quantity: 10,
  reorderLevel: 5,
  supplierId: 's1',
};

describe('ProductsService', () => {
  let service: ProductsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(ProductsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  describe('getAllProducts()', () => {
    it('should make a GET request to /products and return the products', async () => {
      const result = service.getAllProducts();
      const req = httpMock.expectOne('/products');
      expect(req.request.method).toBe('GET');
      req.flush([mockProduct]);
      expect(await result).toEqual([mockProduct]);
    });
  });

  describe('createProduct()', () => {
    it('should make a POST request with the product body and return the new id', async () => {
      const result = service.createProduct(mockInput);
      const req = httpMock.expectOne('/products');
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(mockInput);
      req.flush({ id: 'p2' });
      expect(await result).toEqual({ id: 'p2' });
    });

    it('should reject with the duplicate SKU message from the backend', async () => {
      const result = service.createProduct(mockInput);
      httpMock
        .expectOne('/products')
        .flush(
          { errorMessage: "A product with SKU 'WID-1' already exists." },
          { status: 409, statusText: 'Conflict' },
        );
      await expect(result).rejects.toThrow(
        "A product with SKU 'WID-1' already exists.",
      );
    });
  });

  describe('updateProduct()', () => {
    it('should make a PUT request to /products/{id} with only the editable fields', async () => {
      const update: ProductUpdate = {
        name: 'Widget 2',
        description: '',
        unitPrice: 5,
        reorderLevel: 1,
        supplierId: 's1',
      };
      const result = service.updateProduct('p1', update);
      const req = httpMock.expectOne('/products/p1');
      expect(req.request.method).toBe('PUT');
      expect(req.request.body).toEqual(update);
      req.flush(null);
      await expect(result).resolves.toBeNull();
    });
  });

  describe('deleteProduct()', () => {
    it('should make a DELETE request to /products/{id}', async () => {
      const result = service.deleteProduct('p1');
      const req = httpMock.expectOne('/products/p1');
      expect(req.request.method).toBe('DELETE');
      req.flush(null);
      await expect(result).resolves.toBeNull();
    });

    it('should reject with the backend message when the product is missing', async () => {
      const result = service.deleteProduct('nope');
      httpMock
        .expectOne('/products/nope')
        .flush(
          { errorMessage: 'Product (nope) was not found.' },
          { status: 404, statusText: 'Not Found' },
        );
      await expect(result).rejects.toThrow('Product (nope) was not found.');
    });
  });
});
