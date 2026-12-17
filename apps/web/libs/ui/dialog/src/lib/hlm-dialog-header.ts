import { Directive } from '@angular/core';
import { classes } from '@stockflow/helm/utils';

@Directive({
  selector: '[hlmDialogHeader],hlm-dialog-header',
  exportAs: 'hlmDialogHeader',
  host: { 'data-slot': 'dialog-header' },
})
export class HlmDialogHeader {
  constructor() {
    classes(() => 'flex flex-col gap-2');
  }
}
