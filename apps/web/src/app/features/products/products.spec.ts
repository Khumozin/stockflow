import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HlmDialogService } from '@stockflow/helm/dialog';
import {
  QueryClient,
  provideTanStackQuery,
} from '@tanstack/angular-query-experimental';
import { describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/auth/auth-service';
import { ProductsService } from './data/internal/products-service';
import { Product } from './data/product.model';
import Products from './products';

const base: Product = {
  id: 'p1',
  name: 'Widget',
  sku: 'WID-1',
  description: '',
  unitPrice: 1234.5,
  quantity: 10,
  reorderLevel: 5,
  supplierId: 's1',
  supplierName: 'Acme',
  imageUrl: null,
  createdAt: '2026-12-01T08:00:00Z',
  updatedAt: '2026-12-01T08:00:00Z',
};

const mockProducts: Product[] = [
  base,
  { ...base, id: 'p2', name: 'Gadget', sku: 'GAD-1', quantity: 3 },
  { ...base, id: 'p3', name: 'Gizmo', sku: 'GIZ-1', quantity: 0 },
];

describe('Products', () => {
  let fixture: ComponentFixture<Products>;

  async function setup(
    isAdmin: boolean,
    products: Product[] = mockProducts,
  ): Promise<void> {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTanStackQuery(
          new QueryClient({ defaultOptions: { queries: { retry: false } } }),
        ),
        {
          provide: ProductsService,
          useValue: { getAllProducts: vi.fn().mockResolvedValue(products) },
        },
        { provide: AuthService, useValue: { hasRole: () => isAdmin } },
        { provide: HlmDialogService, useValue: { open: vi.fn() } },
      ],
    });
    fixture = TestBed.createComponent(Products);
    await fixture.whenStable();
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.querySelectorAll('tbody tr').length).toBe(
        products.length || 1,
      );
    });
  }

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';

  it('should render a row per product with the price formatted as rand', async () => {
    await setup(true);
    expect(text()).toContain('Widget');
    expect(text()).toContain('GAD-1');
    expect(text()).toMatch(/R\s*1\s?234,50/);
  });

  it('should show in-stock, low-stock and out-of-stock badges', async () => {
    await setup(true);
    expect(text()).toContain('In stock');
    expect(text()).toContain('Low stock');
    expect(text()).toContain('Out of stock');
  });

  it('should show the add button and row actions to admins', async () => {
    await setup(true);
    expect(text()).toContain('Add product');
    expect(
      fixture.nativeElement.querySelector('[aria-label="Row actions"]'),
    ).not.toBeNull();
  });

  it('should hide the add button and row actions from staff', async () => {
    await setup(false);
    expect(text()).not.toContain('Add product');
    expect(
      fixture.nativeElement.querySelector('[aria-label="Row actions"]'),
    ).toBeNull();
  });

  it('should show the empty message when there are no products', async () => {
    await setup(true, []);
    expect(text()).toContain('No products yet.');
  });
});
