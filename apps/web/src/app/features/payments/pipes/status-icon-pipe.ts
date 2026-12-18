import { Pipe, PipeTransform } from '@angular/core';
import { PaymentStatus } from '../data/payment.model';

export interface StatusDisplay {
  icon: string;
  label: string;
  variant: 'default' | 'secondary' | 'destructive' | 'outline';
}

/** Maps a payment status to an icon name, label and badge variant. */
@Pipe({ name: 'statusIcon' })
export class StatusIconPipe implements PipeTransform {
  transform(status: PaymentStatus): StatusDisplay {
    switch (status) {
      case 'SUCCEEDED':
        return {
          icon: 'lucideCircleCheck',
          label: 'Succeeded',
          variant: 'default',
        };
      case 'FAILED':
        return {
          icon: 'lucideCircleX',
          label: 'Failed',
          variant: 'destructive',
        };
      case 'CANCELLED':
        return { icon: 'lucideBan', label: 'Cancelled', variant: 'outline' };
      case 'PENDING':
        return { icon: 'lucideClock', label: 'Pending', variant: 'secondary' };
    }
  }
}
