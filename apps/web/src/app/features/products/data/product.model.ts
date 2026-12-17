export interface Product {
  id: string;
  name: string;
  sku: string;
  description: string;
  unitPrice: number;
  quantity: number;
  reorderLevel: number;
  supplierId: string;
  supplierName: string;
  imageUrl: string | null;
  createdAt: string;
  updatedAt: string;
}

/** Fields entered when creating a product. */
export interface ProductInput {
  name: string;
  sku: string;
  description: string;
  unitPrice: number;
  quantity: number;
  reorderLevel: number;
  supplierId: string;
}

/** Fields that can change after creation. SKU and quantity are fixed: quantity moves via stock adjustments. */
export type ProductUpdate = Omit<ProductInput, 'sku' | 'quantity'>;

export interface ImageUploadUrl {
  uploadUrl: string;
  objectKey: string;
  expiresAt: string;
}
