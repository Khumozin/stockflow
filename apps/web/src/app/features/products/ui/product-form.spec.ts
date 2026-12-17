import { Component, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  AbstractControl,
  FormGroup,
  ReactiveFormsModule,
} from '@angular/forms';
import {
  QueryClient,
  provideTanStackQuery,
} from '@tanstack/angular-query-experimental';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { SuppliersService } from '../../suppliers/data/internal/suppliers-service';
import { Supplier } from '../../suppliers/data/supplier.model';
import { Product } from '../data/product.model';
import { ProductForm } from './product-form';

const mockSupplier: Supplier = {
  id: 's1',
  name: 'Acme',
  contactName: 'Jane',
  email: 'jane@acme.co.za',
  phone: '123',
  address: '',
  createdAt: '2026-12-01T08:00:00Z',
  updatedAt: '2026-12-01T08:00:00Z',
};

const mockProduct: Product = {
  id: 'p1',
  name: 'Widget',
  sku: 'WID-1',
  description: 'A widget',
  unitPrice: 19.99,
  quantity: 10,
  reorderLevel: 5,
  supplierId: 's1',
  supplierName: 'Acme',
  imageUrl: null,
  createdAt: '2026-12-01T08:00:00Z',
  updatedAt: '2026-12-01T08:00:00Z',
};

@Component({
  imports: [ReactiveFormsModule, ProductForm],
  template: `
    <form [formGroup]="form">
      <app-product-form
        controlKey="product"
        [mode]="mode"
        [product]="product" />
    </form>
  `,
})
class Host {
  mode: 'create' | 'edit' = 'create';
  product?: Product;
  readonly form = new FormGroup<Record<string, AbstractControl>>({});
}

describe('ProductForm', () => {
  let fixture: ComponentFixture<Host>;

  const group = () =>
    fixture.componentInstance.form.get('product') as unknown as FormGroup;

  async function setup(
    mode: 'create' | 'edit',
    product?: Product,
  ): Promise<void> {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTanStackQuery(new QueryClient()),
        {
          provide: SuppliersService,
          useValue: {
            getAllSuppliers: vi.fn().mockResolvedValue([mockSupplier]),
          },
        },
      ],
    });
    fixture = TestBed.createComponent(Host);
    fixture.componentInstance.mode = mode;
    fixture.componentInstance.product = product;
    await fixture.whenStable();
  }

  describe('create mode', () => {
    beforeEach(() => setup('create'));

    it('should require name, SKU and supplier', () => {
      expect(group().get('name')?.hasError('required')).toBe(true);
      expect(group().get('sku')?.hasError('required')).toBe(true);
      expect(group().get('supplierId')?.hasError('required')).toBe(true);
    });

    it('should reject a SKU with spaces', () => {
      group().get('sku')?.setValue('has space');
      expect(group().get('sku')?.hasError('pattern')).toBe(true);
    });

    it('should reject negative price, quantity and reorder level', () => {
      group().patchValue({ unitPrice: -1, quantity: -1, reorderLevel: -1 });
      expect(group().get('unitPrice')?.hasError('min')).toBe(true);
      expect(group().get('quantity')?.hasError('min')).toBe(true);
      expect(group().get('reorderLevel')?.hasError('min')).toBe(true);
    });

    it('should be valid with all required fields filled', () => {
      group().patchValue({ name: 'Widget', sku: 'WID-1', supplierId: 's1' });
      expect(group().valid).toBe(true);
    });

    it('should list the suppliers as options once they load', async () => {
      await vi.waitFor(() => {
        fixture.detectChanges();
        const options = Array.from<HTMLOptionElement>(
          fixture.nativeElement.querySelectorAll('#product-supplier option'),
        ).map(o => o.textContent?.trim());
        expect(options).toContain('Acme');
      });
    });
  });

  describe('edit mode', () => {
    beforeEach(() => setup('edit', mockProduct));

    it('should not include the SKU or quantity controls', () => {
      expect(group().get('sku')).toBeNull();
      expect(group().get('quantity')).toBeNull();
      expect(fixture.nativeElement.querySelector('#product-sku')).toBeNull();
    });

    it('should prefill the editable fields from the product', () => {
      expect(group().getRawValue()).toEqual({
        name: 'Widget',
        description: 'A widget',
        unitPrice: 19.99,
        reorderLevel: 5,
        supplierId: 's1',
      });
    });
  });
});
