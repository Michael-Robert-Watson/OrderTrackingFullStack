import { Component, Input, OnChanges, SimpleChanges, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { OrderService } from '../../services/order.service';
import { Order, OrderStatus, VALID_NEXT_STATUSES } from '../../models/order.model';

@Component({
  selector: 'app-order-tracker',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="card">
      <h2>Order Tracking & Lifecycle</h2>

      <div class="lookup-bar">
        <input
          type="text"
          [(ngModel)]="searchId"
          placeholder="Paste Order GUID to track..."
          (keyup.enter)="lookupOrder()"
        />
        <button type="button" class="btn btn-primary" (click)="lookupOrder()" [disabled]="!searchId.trim()">
          Track Order
        </button>
      </div>

      @if (errorMessage()) {
        <div class="alert-error">{{ errorMessage() }}</div>
      }

      @if (activeOrder(); as order) {
        <div class="order-details">
          <div class="order-header">
            <div>
              <div class="muted">Order ID</div>
              <strong>{{ order.id }}</strong>
              <div class="muted" style="margin-top: 0.35rem;">Customer: <strong>{{ order.customer.name }}</strong></div>
              <div class="muted" style="margin-top: 0.35rem;">Notes: <strong>{{ order.notes }}</strong></div>
              <div class="muted" style="margin-top: 0.35rem;">Currency: <strong>{{ order.currency }}</strong></div>
            </div>
            <div style="text-align: right;">
              <span class="badge badge-{{ order.currentStatus }}">{{ order.currentStatus }}</span>
              <div class="total-badge">{{ order.totalAmount | currency }}</div>
            </div>
          </div>

          @if (availableTransitions().length > 0) {
            <div class="transition-box">
              <h4>Advance Order Status</h4>
              <div class="transition-controls">
                <select [(ngModel)]="selectedNextStatus">
                  @for (status of availableTransitions(); track status) {
                    <option [value]="status">{{ status }}</option>
                  }
                </select>
                <input type="text" [(ngModel)]="statusNotes" placeholder="Optional audit notes..." />
                <button type="button" class="btn btn-primary" (click)="advanceStatus()" [disabled]="updating()">
                  {{ updating() ? 'Updating...' : 'Update Status' }}
                </button>
              </div>
            </div>
          }

          <h4>Line Items</h4>
          <table class="items-table">
            <thead>
              <tr>
                <th>SKU</th>
                <th>Product</th>
                <th>Qty</th>
                <th>Unit Price</th>
                <th>Total</th>
              </tr>
            </thead>
            <tbody>
              @for (item of order.items; track $index) {
                <tr>
                  <td>{{ item.sku }}</td>
                  <td>{{ item.productName }}</td>
                  <td>{{ item.quantity }}</td>
                  <td>{{ item.unitPrice | currency }}</td>
                  <td>{{ item.lineTotal | currency }}</td>
                </tr>
              }
            </tbody>
          </table>

          <h4>Audit History</h4>
          <ul class="timeline">
            @for (entry of order.history; track $index) {
              <li>
                <span class="badge badge-{{ entry.status }}">{{ entry.status }}</span>
                <span class="time">{{ entry.changedAt | date:'medium' }}</span>
                @if (entry.notes) {
                  <span class="notes">— {{ entry.notes }}</span>
                }
              </li>
            }
          </ul>
        </div>
      }
    </div>
  `,
  styles: [`
    h2 { margin-top: 0; font-size: 1.25rem; }
    h4 { margin: 1.25rem 0 0.5rem; font-size: 0.95rem; }
    .lookup-bar { display: flex; gap: 0.5rem; margin-bottom: 1rem; }
    .alert-error { background: #fee2e2; color: #991b1b; padding: 0.75rem; border-radius: 6px; margin-bottom: 1rem; font-size: 0.875rem; }
    .order-header { display: flex; justify-content: space-between; align-items: flex-start; padding-bottom: 1rem; border-bottom: 1px solid #e5e7eb; }
    .muted { font-size: 0.8rem; color: #6b7280; }
    .total-badge { font-size: 1.15rem; font-weight: 700; margin-top: 0.4rem; }
    .transition-box { background: #f9fafb; padding: 0.9rem; border-radius: 6px; margin-top: 1rem; border: 1px solid #e5e7eb; }
    .transition-box h4 { margin-top: 0; }
    .transition-controls { display: grid; grid-template-columns: 160px 1fr auto; gap: 0.5rem; }
    .items-table { width: 100%; border-collapse: collapse; font-size: 0.875rem; }
    .items-table th, .items-table td { text-align: left; padding: 0.5rem; border-bottom: 1px solid #e5e7eb; }
    .timeline { list-style: none; padding: 0; margin: 0; }
    .timeline li { display: flex; align-items: center; gap: 0.65rem; padding: 0.45rem 0; font-size: 0.85rem; }
    .time { color: #6b7280; font-size: 0.8rem; }
    .notes { color: #374151; }
  `]
})
export class OrderTrackerComponent implements OnChanges {
  @Input() selectedOrder: Order | null = null;

  private readonly orderService = inject(OrderService);

  searchId = '';
  activeOrder = signal<Order | null>(null);
  errorMessage = signal<string | null>(null);
  updating = signal(false);
  selectedNextStatus: OrderStatus | '' = '';
  statusNotes = '';

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['selectedOrder'] && this.selectedOrder) {
      this.setOrder(this.selectedOrder);
    }
  }

  availableTransitions(): OrderStatus[] {
    const order = this.activeOrder();
    return order ? VALID_NEXT_STATUSES[order.currentStatus] : [];
  }

  lookupOrder(): void {
    const id = this.searchId.trim();
    if (!id) return;

    this.errorMessage.set(null);
    this.orderService.getOrderById(id).subscribe({
      next: (order) => this.setOrder(order),
      error: (err) => {
        this.activeOrder.set(null);
        this.errorMessage.set(err?.status === 404 ? 'Order not found.' : 'Failed to load order.');
      }
    });
  }

  advanceStatus(): void {
    const order = this.activeOrder();
    if (!order || !this.selectedNextStatus) return;

    this.updating.set(true);
    this.errorMessage.set(null);

    this.orderService.updateStatus(order.id, {
      newStatus: this.selectedNextStatus,
      notes: this.statusNotes.trim() || undefined
    }).subscribe({
      next: (updated) => {
        this.updating.set(false);
        this.statusNotes = '';
        this.setOrder(updated);
      },
      error: (err) => {
        this.updating.set(false);
        this.errorMessage.set(err?.error?.detail || 'Status update failed.');
      }
    });
  }

  private setOrder(order: Order): void {
    this.activeOrder.set(order);
    this.searchId = order.id;
    const next = VALID_NEXT_STATUSES[order.currentStatus];
    this.selectedNextStatus = next.length > 0 ? next[0] : '';
  }
}
