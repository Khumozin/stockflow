import { StockMovement } from '../../inventory/data/stock-movement.model';
import { Payment } from '../../payments/data/payment.model';

export interface LowStockProduct {
  id: string;
  name: string;
  sku: string;
  quantity: number;
  reorderLevel: number;
  supplierName: string;
}

export interface Dashboard {
  totalProducts: number;
  totalSuppliers: number;
  /** Unit price times quantity over all products, in rand. */
  totalStockValue: number;
  lowStockCount: number;
  lowStockProducts: LowStockProduct[];
  recentMovements: StockMovement[];
  /** Null for Staff, who cannot see payments. */
  recentPayments: Payment[] | null;
}
