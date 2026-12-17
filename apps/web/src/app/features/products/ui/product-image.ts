import { Component, input } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideImage } from '@ng-icons/lucide';
import { HlmAvatarImports } from '@stockflow/helm/avatar';

/** Thumbnail from a presigned S3 URL, with a fallback icon. A plain img is used because the URL is dynamic. */
@Component({
  selector: 'app-product-image',
  imports: [HlmAvatarImports, NgIcon],
  providers: [provideIcons({ lucideImage })],
  template: `
    <hlm-avatar>
      @if (url(); as src) {
        <img hlmAvatarImage [src]="src" [alt]="name()" />
      }
      <span hlmAvatarFallback><ng-icon name="lucideImage" size="sm" /></span>
    </hlm-avatar>
  `,
  styles: '',
})
export class ProductImage {
  readonly name = input.required<string>();
  readonly url = input<string | null>(null);
}
