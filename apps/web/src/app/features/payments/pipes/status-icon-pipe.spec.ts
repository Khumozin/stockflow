import { describe, expect, it } from 'vitest';
import { PaymentStatus } from '../data/payment.model';
import { StatusIconPipe } from './status-icon-pipe';

describe('StatusIconPipe', () => {
  const pipe = new StatusIconPipe();

  it.each<[PaymentStatus, string, string]>([
    ['SUCCEEDED', 'lucideCircleCheck', 'Succeeded'],
    ['FAILED', 'lucideCircleX', 'Failed'],
    ['CANCELLED', 'lucideBan', 'Cancelled'],
    ['PENDING', 'lucideClock', 'Pending'],
  ])('should show %s with icon %s and label %s', (status, icon, label) => {
    expect(pipe.transform(status)).toMatchObject({ icon, label });
  });

  it('should show failures as destructive', () => {
    expect(pipe.transform('FAILED').variant).toBe('destructive');
  });
});
