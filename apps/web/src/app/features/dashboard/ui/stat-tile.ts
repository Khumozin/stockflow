import { Component, input } from '@angular/core';
import { NgIcon } from '@ng-icons/core';
import { HlmCardImports } from '@stockflow/helm/card';

/** One headline number on the dashboard. */
@Component({
  selector: 'app-stat-tile',
  imports: [HlmCardImports, NgIcon],
  template: `
    <section hlmCard>
      <div hlmCardHeader>
        <h2 hlmCardTitle class="text-muted-foreground text-sm font-medium">
          {{ label() }}
        </h2>
        <div hlmCardAction>
          <ng-icon [name]="icon()" size="sm" aria-hidden="true" />
        </div>
      </div>
      <div hlmCardContent>
        <p class="text-2xl font-semibold">{{ value() }}</p>
        @if (hint(); as text) {
          <p class="text-muted-foreground text-xs">{{ text }}</p>
        }
      </div>
    </section>
  `,
  styles: '',
})
export class StatTile {
  readonly label = input.required<string>();
  readonly value = input.required<string>();
  readonly icon = input.required<string>();
  readonly hint = input<string>();
}
