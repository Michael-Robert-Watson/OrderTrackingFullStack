import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { OrderCaptureComponent } from './components/order-capture/order-capture.component';
import { OrderTrackerComponent } from './components/order-tracker/order-tracker.component';
import { OrderService } from './services/order.service';
import { Order } from './models/order.model';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, OrderCaptureComponent, OrderTrackerComponent],
  template: `
    <header class="topbar">
      <div class="container">
        <h1>Order Intake & Tracking Portal</h1>
        <span class="subtitle">.NET 8 + SQLite + Angular 18</span>
      </div>
    </header>

    <main class="container main-grid">
      <section>
        <app-order-capture (orderCreated)="onOrderCreated($event)" />

        <div class="card">
          <div class="recent-header">
            <h2>Recent Orders</h2>
            <button type="button" class="btn btn-secondary" (click)="loadRecentOrders()">Refresh</button>
          </div>

          @if (recentOrders().length === 0) {
            <p class="empty">No orders captured yet.</p>
          } @else {
            <table class="recent-table">
              <thead>
                <tr>
                  <th>Customer</th>
                  <th>Status</th>
                  <th>Total</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (order of recentOrders(); track order.id) {
                  <tr>
                    <td>
                      <strong>{{ order.customerReference }}</strong>
                      <div class="id-sub">{{ order.id }}</div>
                    </td>
                    <td><span class="badge badge-{{ order.currentStatus }}">{{ order.currentStatus }}</span></td>
                    <td>{{ order.totalAmount | currency }}</td>
                    <td>
                      <button type="button" class="btn btn-secondary" (click)="selectOrder(order)">
                        Inspect
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </div>
      </section>

      <section>
        <app-order-tracker [selectedOrder]="selectedOrder()" />
      </section>
    </main>
  `,
  styles: [`
    .topbar { background: #111827; color: #ffffff; padding: 1rem 0; margin-bottom: 1.5rem; }
    .topbar .container { display: flex; justify-content: space-between; align-items: center; }
    .topbar h1 { margin: 0; font-size: 1.25rem; }
    .subtitle { font-size: 0.8rem; color: #9ca3af; }
    .container { max-width: 1280px; margin: 0 auto; padding: 0 1.25rem; }
    .main-grid { display: grid; grid-template-columns: 1.15fr 0.85fr; gap: 1.5rem; align-items: start; }
    .recent-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.75rem; }
    .recent-header h2 { margin: 0; font-size: 1.15rem; }
    .recent-table { width: 100%; border-collapse: collapse; font-size: 0.875rem; }
    .recent-table th, .recent-table td { text-align: left; padding: 0.6rem 0.5rem; border-bottom: 1px solid #e5e7eb; }
    .id-sub { font-size: 0.72rem; color: #6b7280; font-family: monospace; }
    .empty { color: #6b7280; font-size: 0.875rem; }
    @media (max-width: 960px) {
      .main-grid { grid-template-columns: 1fr; }
    }
  `]
})
export class AppComponent implements OnInit {
  private readonly orderService = inject(OrderService);

  recentOrders = signal<Order[]>([]);
  selectedOrder = signal<Order | null>(null);

  ngOnInit(): void {
    this.loadRecentOrders();
  }

  loadRecentOrders(): void {
    this.orderService.getRecentOrders().subscribe({
      next: (orders) => this.recentOrders.set(orders),
      error: () => {}
    });
  }

  onOrderCreated(order: Order): void {
    this.selectedOrder.set(order);
    this.loadRecentOrders();
  }

  selectOrder(order: Order): void {
    this.selectedOrder.set(order);
  }
}
