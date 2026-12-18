export type PaymentStatus = 'PENDING' | 'SUCCEEDED' | 'FAILED' | 'CANCELLED';

export interface Payment {
  id: string;
  supplierId: string;
  supplierName: string;
  invoiceReference: string;
  amount: number;
  status: PaymentStatus;
  /** "Mock" or "Stitch". Shown so a mocked payment is never mistaken for a real one. */
  provider: string;
  /** Where the payer approves the payment at their bank. Only present while pending. */
  redirectUrl: string | null;
  failureReason: string | null;
  createdByName: string;
  createdAt: string;
  completedAt: string | null;
}

/** Fields entered when starting a payment. */
export interface PaymentInput {
  supplierId: string;
  invoiceReference: string;
  amount: number;
}
