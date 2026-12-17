export interface Supplier {
  id: string;
  name: string;
  contactName: string;
  email: string;
  phone: string;
  address: string;
  createdAt: string;
  updatedAt: string;
}

/** Fields the user edits when creating or updating a supplier. */
export interface SupplierInput {
  name: string;
  contactName: string;
  email: string;
  phone: string;
  address: string;
}
