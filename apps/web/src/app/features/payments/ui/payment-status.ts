import { Component, input } from '@angular/core';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  lucideBan,
  lucideCircleCheck,
  lucideCircleX,
  lucideClock,
} from '@ng-icons/lucide';
import { HlmBadgeImports } from '@stockflow/helm/badge';
import { PaymentStatus } from '../data/payment.model';
import { StatusIconPipe } from '../pipes/status-icon-pipe';

@Component({
  selector: 'app-payment-status',
  imports: [HlmBadgeImports, NgIcon, StatusIconPipe],
  providers: [
    provideIcons({ lucideBan, lucideCircleCheck, lucideCircleX, lucideClock }),
  ],
  template: `
    @let display = status() | statusIcon;
    <span hlmBadge [variant]="display.variant" class="gap-1">
      <ng-icon [name]="display.icon" size="14" aria-hidden="true" />
      {{ display.label }}
    </span>
  `,
  styles: '',
})
export class PaymentStatusBadge {
  readonly status = input.required<PaymentStatus>();
}
