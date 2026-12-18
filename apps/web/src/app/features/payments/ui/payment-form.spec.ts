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
import { SuppliersService } from '../../suppliers/data/internal/suppliers-service';
import { PaymentForm } from './payment-form';

@Component({
  imports: [ReactiveFormsModule, PaymentForm],
  template: `
    <form [formGroup]="form">
      <app-payment-form controlKey="payment" />
    </form>
  `,
})
class Host {
  readonly form = new FormGroup<Record<string, AbstractControl>>({});
}

describe('PaymentForm', () => {
  let fixture: ComponentFixture<Host>;

  const group = () =>
    fixture.componentInstance.form.get('payment') as unknown as FormGroup;

  async function setup(): Promise<void> {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTanStackQuery(new QueryClient()),
        {
          provide: SuppliersService,
          useValue: {
            getAllSuppliers: vi
              .fn()
              .mockResolvedValue([{ id: 's1', name: 'Acme' }]),
          },
        },
      ],
    });
    fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
  }

  it('should require supplier and invoice reference', async () => {
    await setup();
    expect(group().get('supplierId')?.hasError('required')).toBe(true);
    expect(group().get('invoiceReference')?.hasError('required')).toBe(true);
  });

  it('should reject a zero or negative amount', async () => {
    await setup();
    group().get('amount')?.setValue(0);
    expect(group().get('amount')?.hasError('min')).toBe(true);
    group().get('amount')?.setValue(-5);
    expect(group().get('amount')?.hasError('min')).toBe(true);
  });

  it('should reject more than two decimal places', async () => {
    await setup();
    group().get('amount')?.setValue(10.123);
    expect(group().get('amount')?.hasError('pattern')).toBe(true);
    group().get('amount')?.setValue(10.12);
    expect(group().get('amount')?.valid).toBe(true);
  });

  it('should reject an invoice reference over 20 characters or with spaces', async () => {
    await setup();
    group().get('invoiceReference')?.setValue('A'.repeat(21));
    expect(group().get('invoiceReference')?.hasError('maxlength')).toBe(true);
    group().get('invoiceReference')?.setValue('has space');
    expect(group().get('invoiceReference')?.hasError('pattern')).toBe(true);
  });

  it('should be valid when everything is filled in', async () => {
    await setup();
    group().patchValue({
      supplierId: 's1',
      invoiceReference: 'INV-001',
      amount: 1250.5,
    });
    expect(group().valid).toBe(true);
  });

  it('should list suppliers once they load', async () => {
    await setup();
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(
        fixture.nativeElement.querySelector('#payment-supplier').textContent,
      ).toContain('Acme');
    });
  });
});
