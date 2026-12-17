import { Component, computed, input } from '@angular/core';
import { HlmBadgeImports } from '@stockflow/helm/badge';
import { StockLevelPipe } from '../pipes/stock-level-pipe';

@Component({
  selector: 'app-stock-badge',
  imports: [HlmBadgeImports, StockLevelPipe],
  template: `
    @let level = _product() | stockLevel;
    <span hlmBadge [variant]="level.variant">{{ level.label }}</span>
  `,
  styles: '',
})
export class StockBadge {
  readonly quantity = input.required<number>();
  readonly reorderLevel = input.required<number>();

  protected readonly _product = computed(() => ({
    quantity: this.quantity(),
    reorderLevel: this.reorderLevel(),
  }));
}
