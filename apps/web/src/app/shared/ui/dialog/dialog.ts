import { Component, input } from '@angular/core';
import { NgIcon } from '@ng-icons/core';
import { HlmDialogImports } from '@stockflow/helm/dialog';

/** Dialog shell. Project form fields into `[content]` and buttons into `[actions]`. */
@Component({
  selector: 'app-dialog',
  imports: [HlmDialogImports, NgIcon],
  template: `
    <hlm-dialog-header>
      <h2 hlmDialogTitle class="flex items-center gap-2">
        @if (icon(); as name) {
          <ng-icon [name]="name" size="sm" />
        }
        {{ title() }}
      </h2>
      <p hlmDialogDescription>{{ description() }}</p>
    </hlm-dialog-header>
    <div class="py-4"><ng-content select="[content]" /></div>
    <hlm-dialog-footer><ng-content select="[actions]" /></hlm-dialog-footer>
  `,
  styles: '',
})
export class Dialog {
  readonly title = input.required<string>();
  readonly description = input.required<string>();
  readonly icon = input<string>();
}
