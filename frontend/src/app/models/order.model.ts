export type OrderStatus =
  | 'Created'
  | 'Validated'
  | 'Processing'
  | 'Shipped'
  | 'Delivered'
  | 'Cancelled';

export interface CreateOrderRequest {
  customerReference: string;
  idempotencyKey?: string;
  items: CreateOrderItemDto[];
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
  customerReference: string;
  currentStatus: OrderStatus;
  createdAt: string;
  items: OrderItem[];
  history: StatusHistoryEntry[];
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
