import { describe, expect, it } from 'vitest';
import { StockLevelPipe } from './stock-level-pipe';

describe('StockLevelPipe', () => {
  const pipe = new StockLevelPipe();

  it('should report out of stock when the quantity is zero', () => {
    expect(pipe.transform({ quantity: 0, reorderLevel: 5 })).toEqual({
      label: 'Out of stock',
      variant: 'destructive',
    });
  });

  it('should report low stock when the quantity is at the reorder level', () => {
    expect(pipe.transform({ quantity: 5, reorderLevel: 5 })).toEqual({
      label: 'Low stock',
      variant: 'secondary',
    });
  });

  it('should report low stock when the quantity is below the reorder level', () => {
    expect(pipe.transform({ quantity: 2, reorderLevel: 5 }).label).toBe(
      'Low stock',
    );
  });

  it('should report in stock when the quantity is above the reorder level', () => {
    expect(pipe.transform({ quantity: 6, reorderLevel: 5 })).toEqual({
      label: 'In stock',
      variant: 'default',
    });
  });

  it('should treat a negative quantity as out of stock', () => {
    expect(pipe.transform({ quantity: -1, reorderLevel: 0 }).label).toBe(
      'Out of stock',
    );
  });
});
