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
import { describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../../core/auth/auth-service';
import { ProductsService } from '../../products/data/internal/products-service';
import { Product } from '../../products/data/product.model';
import { StockAdjustForm } from './stock-adjust-form';

const product: Product = {
  id: 'p1',
  name: 'Widget',
  sku: 'WID-1',
  description: '',
  unitPrice: 10,
  quantity: 10,
  reorderLevel: 5,
  supplierId: 's1',
  supplierName: 'Acme',
  imageUrl: null,
  createdAt: '2026-12-01T08:00:00Z',
  updatedAt: '2026-12-01T08:00:00Z',
};

@Component({
  imports: [ReactiveFormsModule, StockAdjustForm],
  template: `
    <form [formGroup]="form">
      <app-stock-adjust-form controlKey="adjustment" />
    </form>
  `,
})
class Host {
  readonly form = new FormGroup<Record<string, AbstractControl>>({});
}

describe('StockAdjustForm', () => {
  let fixture: ComponentFixture<Host>;

  const group = () =>
    fixture.componentInstance.form.get('adjustment') as unknown as FormGroup;
  const typeOptions = () =>
    Array.from<HTMLOptionElement>(
      fixture.nativeElement.querySelectorAll('#adjust-type option'),
    ).map(o => o.value);

  async function setup(isAdmin: boolean): Promise<void> {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTanStackQuery(new QueryClient()),
        {
          provide: ProductsService,
          useValue: { getAllProducts: vi.fn().mockResolvedValue([product]) },
        },
        { provide: AuthService, useValue: { hasRole: () => isAdmin } },
      ],
    });
    fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
  }

  it('should require a product and a reason', async () => {
    await setup(true);
    expect(group().get('productId')?.hasError('required')).toBe(true);
    expect(group().get('reason')?.hasError('required')).toBe(true);
  });

  it('should reject a quantity below 1', async () => {
    await setup(true);
    group().get('quantity')?.setValue(0);
    expect(group().get('quantity')?.hasError('min')).toBe(true);
  });

  it('should be valid when product, quantity and reason are filled', async () => {
    await setup(true);
    group().patchValue({ productId: 'p1', quantity: 3, reason: 'Sold' });
    expect(group().valid).toBe(true);
  });

  it('should offer both directions to an Admin', async () => {
    await setup(true);
    fixture.detectChanges();
    expect(typeOptions()).toEqual(['Decrease', 'Increase']);
  });

  it('should offer only Decrease to Staff', async () => {
    await setup(false);
    fixture.detectChanges();
    expect(typeOptions()).toEqual(['Decrease']);
  });

  it('should list products with their current stock once they load', async () => {
    await setup(true);
    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.querySelector('#adjust-product')
        .textContent as string;
      expect(text).toContain('Widget (WID-1)');
      expect(text).toContain('10');
    });
  });
});
