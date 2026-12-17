import { Component, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  AbstractControl,
  FormGroup,
  ReactiveFormsModule,
} from '@angular/forms';
import { beforeEach, describe, expect, it } from 'vitest';
import { Supplier } from '../data/supplier.model';
import { SupplierForm } from './supplier-form';

const existing: Supplier = {
  id: 'a1',
  name: 'Acme',
  contactName: 'Jane',
  email: 'jane@acme.co.za',
  phone: '123',
  address: '',
  createdAt: '2026-12-01T08:30:00Z',
  updatedAt: '2026-12-01T08:30:00Z',
};

@Component({
  imports: [ReactiveFormsModule, SupplierForm],
  template: `
    <form [formGroup]="form">
      <app-supplier-form controlKey="supplier" [supplier]="supplier" />
    </form>
  `,
})
class Host {
  supplier?: Supplier;
  readonly form = new FormGroup<Record<string, AbstractControl>>({});
}

describe('SupplierForm', () => {
  let fixture: ComponentFixture<Host>;

  const group = () =>
    fixture.componentInstance.form.get('supplier') as unknown as FormGroup;

  async function setup(supplier?: Supplier): Promise<void> {
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection()],
    });
    fixture = TestBed.createComponent(Host);
    fixture.componentInstance.supplier = supplier;
    await fixture.whenStable();
  }

  describe('validation', () => {
    beforeEach(() => setup());

    it('should register its group in the parent form under the control key', () => {
      expect(group()).toBeTruthy();
    });

    it('should be invalid when required fields are empty', () => {
      expect(group().invalid).toBe(true);
      expect(group().get('name')?.hasError('required')).toBe(true);
      expect(group().get('contactName')?.hasError('required')).toBe(true);
      expect(group().get('email')?.hasError('required')).toBe(true);
      expect(group().get('phone')?.hasError('required')).toBe(true);
    });

    it('should reject a malformed email address', () => {
      group().get('email')?.setValue('not-an-email');
      expect(group().get('email')?.hasError('email')).toBe(true);
    });

    it('should reject a name longer than 100 characters', () => {
      group().get('name')?.setValue('a'.repeat(101));
      expect(group().get('name')?.hasError('maxlength')).toBe(true);
    });

    it('should be valid when all required fields are filled and the address is empty', () => {
      group().patchValue({
        name: 'Acme',
        contactName: 'Jane',
        email: 'jane@acme.co.za',
        phone: '123',
      });
      expect(group().valid).toBe(true);
    });

    it('should remove its group from the parent form when destroyed', () => {
      fixture.destroy();
      expect(fixture.componentInstance.form.get('supplier')).toBeNull();
    });
  });

  describe('when editing', () => {
    beforeEach(() => setup(existing));

    it('should prefill the form with the existing supplier', () => {
      expect(group().getRawValue()).toMatchObject({
        name: 'Acme',
        contactName: 'Jane',
        email: 'jane@acme.co.za',
        phone: '123',
      });
      expect(group().valid).toBe(true);
    });
  });
});
