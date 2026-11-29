export type OrderStatus =
  | 'Created'
  | 'Validated'
  | 'Processing'
  | 'Shipped'
  | 'Delivered'
  | 'Cancelled';

export interface CreateOrderRequest {
  customerId: string;
  currency: string;
  notes?: string | null;
  idempotencyKey?: string;
  items: CreateOrderItemDto[];
}

export interface Customer {
  id: string;
  name: string;
  email: string;
}

export interface OrderResponse {
  id: string;
  customerId: string;
  customer: Customer;
  currency: string;
  notes?: string | null;
  currentStatus: string;
  createdAt: string;
  totalAmount: number;
  items?: {
    sku: string;
    productName: string;
    quantity: number;
    unitPrice: number;
    lineTotal: number;
  }[];
  history: {
    status: string;
    changedAt: string;
    notes?: string;
  }[];
}

export interface UpdateStatusRequest {
  newStatus: OrderStatus;
  notes?: string;
}

export interface OrderItem {
  sku: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface StatusHistoryEntry {
  status: OrderStatus;
  changedAt: string;
  notes?: string;
}

export interface Order {
  id: string;
  customerId: string;
  customer: Customer;
  currentStatus: OrderStatus;
  createdAt: string;
  items: OrderItem[];
  history: StatusHistoryEntry[];
  notes?: string | null;
  currency: string;
  totalAmount: number;
}

export interface Product {
  sku: string;
  name: string;
  unitPrice: number;
}

export interface CreateOrderItemDto {
  sku: string;
  quantity: number;
}

export const VALID_NEXT_STATUSES: Record<OrderStatus, OrderStatus[]> = {
  Created: ['Validated', 'Cancelled'],
  Validated: ['Processing', 'Cancelled'],
  Processing: ['Shipped'],
  Shipped: ['Delivered'],
  Delivered: [],
  Cancelled: []
};
