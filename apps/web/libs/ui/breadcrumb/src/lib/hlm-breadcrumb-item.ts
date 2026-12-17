import { Directive } from '@angular/core';
import { classes } from '@stockflow/helm/utils';

@Directive({
  selector: '[hlmBreadcrumbItem]',
  exportAs: 'hlmBreadcrumbItem',
  host: {
    'data-slot': 'breadcrumb-item',
  },
})
export class HlmBreadcrumbItem {
  constructor() {
    classes(() => 'inline-flex items-center gap-1');
  }
}
