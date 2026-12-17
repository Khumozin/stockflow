import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ProductImageUpload } from './product-image-upload';

describe('ProductImageUpload', () => {
  let fixture: ComponentFixture<ProductImageUpload>;
  let emitted: (File | null)[];

  const input = () =>
    fixture.nativeElement.querySelector(
      'input[type="file"]',
    ) as HTMLInputElement;
  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';

  async function pick(file: File): Promise<void> {
    Object.defineProperty(input(), 'files', {
      value: [file],
      configurable: true,
    });
    input().dispatchEvent(new Event('change'));
    await fixture.whenStable();
  }

  beforeEach(async () => {
    URL.createObjectURL = vi.fn(() => 'blob:preview');
    URL.revokeObjectURL = vi.fn();
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection()],
    });
    fixture = TestBed.createComponent(ProductImageUpload);
    emitted = [];
    fixture.componentInstance.fileChange.subscribe(f => emitted.push(f));
    await fixture.whenStable();
  });

  afterEach(() => vi.restoreAllMocks());

  it('should emit a valid file and show its preview', async () => {
    const file = new File([new Uint8Array(500)], 'a.png', {
      type: 'image/png',
    });
    await pick(file);

    expect(emitted).toEqual([file]);
    expect(
      fixture.nativeElement.querySelector('img')?.getAttribute('src'),
    ).toBe('blob:preview');
  });

  it('should reject a GIF, show an error and emit null', async () => {
    await pick(new File([new Uint8Array(500)], 'a.gif', { type: 'image/gif' }));

    expect(text()).toContain('The image must be a JPEG, PNG or WebP file.');
    expect(emitted).toEqual([null]);
    expect(fixture.nativeElement.querySelector('img')).toBeNull();
  });

  it('should reject a file larger than 2 MB', async () => {
    await pick(
      new File([new Uint8Array(2 * 1024 * 1024 + 1)], 'big.png', {
        type: 'image/png',
      }),
    );

    expect(text()).toContain('The image must not be larger than 2 MB.');
    expect(emitted).toEqual([null]);
  });

  it('should clear the selection and emit null when the user removes the image', async () => {
    await pick(new File([new Uint8Array(500)], 'a.png', { type: 'image/png' }));
    const remove = [...fixture.nativeElement.querySelectorAll('button')].find(
      b => (b as HTMLElement).textContent?.includes('Remove'),
    ) as HTMLButtonElement;
    remove.click();
    await fixture.whenStable();

    expect(emitted.at(-1)).toBeNull();
    expect(fixture.nativeElement.querySelector('img')).toBeNull();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:preview');
  });

  it('should show the existing image until a new file is picked', async () => {
    fixture.componentRef.setInput('currentUrl', 'https://s3.test/existing.png');
    await fixture.whenStable();

    expect(
      fixture.nativeElement.querySelector('img')?.getAttribute('src'),
    ).toBe('https://s3.test/existing.png');
  });
});
