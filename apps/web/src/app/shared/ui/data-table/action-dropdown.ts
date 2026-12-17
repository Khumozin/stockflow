import { Component, input } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { lucideEllipsis } from '@ng-icons/lucide';
import { HlmButtonImports } from '@stockflow/helm/button';
import { HlmDropdownMenuImports } from '@stockflow/helm/dropdown-menu';

export interface RowAction {
  label: string;
  onSelect: () => void;
  destructive?: boolean;
}

@Component({
  selector: 'app-action-dropdown',
  imports: [NgIcon, HlmButtonImports, HlmDropdownMenuImports],
  providers: [provideIcons({ lucideEllipsis })],
  template: `
    <button
      hlmBtn
      variant="ghost"
      size="icon"
      aria-label="Row actions"
      [hlmDropdownMenuTrigger]="menu">
      <ng-icon hlm name="lucideEllipsis" size="sm" />
    </button>
    <ng-template #menu>
      <div hlmDropdownMenu class="w-40">
        @for (action of actions(); track action.label) {
          <button
            hlmDropdownMenuItem
            [class.text-destructive]="action.destructive"
            (triggered)="action.onSelect()">
            {{ action.label }}
          </button>
        }
      </div>
    </ng-template>
  `,
  styles: '',
})
export class ActionDropdown {
  readonly actions = input.required<RowAction[]>();
}
