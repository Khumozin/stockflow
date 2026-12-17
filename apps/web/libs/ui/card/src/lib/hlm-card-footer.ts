import { Directive } from '@angular/core';
import { classes } from '@stockflow/helm/utils';

@Directive({
  selector: '[hlmCardFooter],hlm-card-footer',
  exportAs: 'hlmCardFooter',
  host: { 'data-slot': 'card-footer' },
})
export class HlmCardFooter {
  constructor() {
    classes(
      () =>
        'bg-muted/50 flex items-center rounded-b-xl border-t p-(--card-spacing)',
    );
  }
}
