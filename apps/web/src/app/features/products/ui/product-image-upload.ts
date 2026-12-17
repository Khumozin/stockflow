import {
  Component,
  ElementRef,
  OnDestroy,
  computed,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmFieldImports } from '@stockflow/helm/field';
import { HlmInputImports } from '@stockflow/helm/input';
import {
  ALLOWED_IMAGE_TYPES,
  validateImageFile,
} from '../../../shared/utils/image-file';

/** File picker for the product image. Validates the file locally; the parent performs the upload. */
@Component({
  selector: 'app-product-image-upload',
  imports: [HlmButtonImports, HlmFieldImports, HlmInputImports],
  template: `
    <div hlmField>
      <label hlmFieldLabel for="product-image">Image (optional)</label>
      <div class="flex items-center gap-4">
        @if (_preview(); as src) {
          <img
            [src]="src"
            alt="Selected product image preview"
            class="size-16 rounded-md border object-cover" />
        }
        <div class="flex flex-1 flex-col gap-2">
          <input
            #picker
            hlmInput
            id="product-image"
            type="file"
            [accept]="_accept"
            (change)="onPick($event)" />
          @if (_preview()) {
            <button
              hlmBtn
              type="button"
              variant="ghost"
              size="sm"
              class="self-start"
              (click)="clear()">
              Remove selected image
            </button>
          }
        </div>
      </div>
      @if (_error(); as message) {
        <p class="text-destructive text-sm" role="alert">{{ message }}</p>
      } @else {
        <p class="text-muted-foreground text-sm">
          JPEG, PNG or WebP, up to 2 MB.
        </p>
      }
    </div>
  `,
  styles: '',
})
export class ProductImageUpload implements OnDestroy {
  /** Presigned URL of the image the product already has, shown until a new file is picked. */
  readonly currentUrl = input<string | null>(null);
  readonly fileChange = output<File | null>();

  protected readonly _accept = ALLOWED_IMAGE_TYPES.join(',');
  protected readonly _error = signal<string | null>(null);
  readonly #objectUrl = signal<string | null>(null);
  protected readonly _preview = computed(
    () => this.#objectUrl() ?? this.currentUrl(),
  );
  private readonly _picker = viewChild<ElementRef<HTMLInputElement>>('picker');

  protected onPick(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0] ?? null;
    if (!file) {
      this.clear();
      return;
    }

    const problem = validateImageFile(file);
    if (problem) {
      this.#reset();
      this._error.set(problem);
      return;
    }

    this._error.set(null);
    this.#revoke();
    this.#objectUrl.set(URL.createObjectURL(file));
    this.fileChange.emit(file);
  }

  protected clear(): void {
    this.#reset();
    this._error.set(null);
  }

  ngOnDestroy(): void {
    this.#revoke();
  }

  #reset(): void {
    this.#revoke();
    this.#objectUrl.set(null);
    const input = this._picker()?.nativeElement;
    if (input) {
      input.value = '';
    }
    this.fileChange.emit(null);
  }

  #revoke(): void {
    const url = this.#objectUrl();
    if (url) {
      URL.revokeObjectURL(url);
    }
  }
}
