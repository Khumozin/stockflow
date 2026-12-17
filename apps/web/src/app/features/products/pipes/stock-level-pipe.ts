import { Pipe, PipeTransform } from '@angular/core';

export interface StockLevel {
  label: string;
  variant: 'default' | 'secondary' | 'destructive';
}

/** Maps a product's quantity and reorder level to a badge label and variant. */
@Pipe({ name: 'stockLevel' })
export class StockLevelPipe implements PipeTransform {
  transform(product: { quantity: number; reorderLevel: number }): StockLevel {
    if (product.quantity <= 0) {
      return { label: 'Out of stock', variant: 'destructive' };
    }
    if (product.quantity <= product.reorderLevel) {
      return { label: 'Low stock', variant: 'secondary' };
    }
    return { label: 'In stock', variant: 'default' };
  }
}
