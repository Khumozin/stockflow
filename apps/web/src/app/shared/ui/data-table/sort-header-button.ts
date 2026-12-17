import { Component, input } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  lucideArrowDown,
  lucideArrowUp,
  lucideArrowUpDown,
} from '@ng-icons/lucide';
import { HlmButtonImports } from '@stockflow/helm/button';

/** The slice of a TanStack column this header needs, so it works for any row type. */
export interface SortableColumn {
  getIsSorted(): false | 'asc' | 'desc';
  getToggleSortingHandler(): ((event: unknown) => void) | undefined;
}

@Component({
  selector: 'app-sort-header-button',
  imports: [NgIcon, HlmButtonImports],
  providers: [
    provideIcons({ lucideArrowDown, lucideArrowUp, lucideArrowUpDown }),
  ],
  template: `
    <button
      hlmBtn
      variant="ghost"
      size="sm"
      class="-ml-3"
      (click)="column().getToggleSortingHandler()?.($event)">
      {{ title() }}
      <ng-icon hlm [name]="icon()" size="sm" />
    </button>
  `,
  styles: '',
})
export class SortHeaderButton {
  readonly title = input.required<string>();
  readonly column = input.required<SortableColumn>();

  protected icon(): string {
    const sorted = this.column().getIsSorted();
    return sorted === 'asc'
      ? 'lucideArrowUp'
      : sorted === 'desc'
        ? 'lucideArrowDown'
        : 'lucideArrowUpDown';
  }
}
