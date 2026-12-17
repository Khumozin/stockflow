export type StockMovementType = 'Increase' | 'Decrease';

export interface StockMovement {
  id: string;
  productId: string;
  productName: string;
  sku: string;
  type: StockMovementType;
  quantity: number;
  quantityAfter: number;
  reason: string;
  createdByName: string;
  createdAt: string;
}

/** Fields entered when recording a stock adjustment. */
export interface StockAdjustmentInput {
  productId: string;
  type: StockMovementType;
  quantity: number;
  reason: string;
}
