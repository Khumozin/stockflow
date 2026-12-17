import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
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

  describe('uploadProductImage()', () => {
    const png = new File([new Uint8Array(1000)], 'photo.png', {
      type: 'image/png',
    });

    it('should request an upload URL, PUT the file to S3 with its content type, then confirm the key', async () => {
      const result = service.uploadProductImage('p1', png);

      const urlReq = httpMock.expectOne('/products/p1/image/upload-url');
      expect(urlReq.request.method).toBe('POST');
      expect(urlReq.request.body).toEqual({
        contentType: 'image/png',
        sizeBytes: 1000,
      });
      urlReq.flush({
        uploadUrl: 'https://s3.test/signed',
        objectKey: 'products/p1/a.png',
        expiresAt: '2026-12-17T10:05:00Z',
      });

      const s3Req = await vi.waitFor(() =>
        httpMock.expectOne('https://s3.test/signed'),
      );
      expect(s3Req.request.method).toBe('PUT');
      expect(s3Req.request.body).toBe(png);
      expect(s3Req.request.headers.get('Content-Type')).toBe('image/png');
      s3Req.flush(null);

      const confirmReq = await vi.waitFor(() =>
        httpMock.expectOne('/products/p1/image'),
      );
      expect(confirmReq.request.method).toBe('PUT');
      expect(confirmReq.request.body).toEqual({
        objectKey: 'products/p1/a.png',
      });
      confirmReq.flush(null);

      await expect(result).resolves.toBeUndefined();
    });

    it('should reject an invalid file without making any request', async () => {
      const gif = new File([new Uint8Array(10)], 'a.gif', {
        type: 'image/gif',
      });
      await expect(service.uploadProductImage('p1', gif)).rejects.toThrow(
        'The image must be a JPEG, PNG or WebP file.',
      );
    });

    it('should reject with a storage message and never confirm when the S3 upload fails', async () => {
      const result = service.uploadProductImage('p1', png);
      httpMock
        .expectOne('/products/p1/image/upload-url')
        .flush({
          uploadUrl: 'https://s3.test/signed',
          objectKey: 'k',
          expiresAt: 'x',
        });

      const s3Req = await vi.waitFor(() =>
        httpMock.expectOne('https://s3.test/signed'),
      );
      s3Req.flush('denied', { status: 403, statusText: 'Forbidden' });

      await expect(result).rejects.toThrow(
        'Uploading the image to storage failed.',
      );
      httpMock.expectNone('/products/p1/image');
    });

    it('should reject with the backend message when the BFF refuses to issue an upload URL', async () => {
      const result = service.uploadProductImage('p1', png);
      httpMock
        .expectOne('/products/p1/image/upload-url')
        .flush(
          { errorMessage: 'Product (p1) was not found.' },
          { status: 404, statusText: 'Not Found' },
        );

      await expect(result).rejects.toThrow('Product (p1) was not found.');
    });

    it('should surface the backend message when confirming the image fails', async () => {
      const result = service.uploadProductImage('p1', png);
      httpMock
        .expectOne('/products/p1/image/upload-url')
        .flush({
          uploadUrl: 'https://s3.test/signed',
          objectKey: 'k',
          expiresAt: 'x',
        });
      (
        await vi.waitFor(() => httpMock.expectOne('https://s3.test/signed'))
      ).flush(null);
      (await vi.waitFor(() => httpMock.expectOne('/products/p1/image'))).flush(
        {
          errorMessage:
            'The uploaded image must be a JPEG, PNG or WebP of at most 2 MB.',
        },
        { status: 400, statusText: 'Bad Request' },
      );

      await expect(result).rejects.toThrow('at most 2 MB');
    });
  });
});
