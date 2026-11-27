import { Component, EventEmitter, OnInit, Output, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormArray, FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { OrderService } from '../../services/order.service';
import { CreateOrderRequest, Order, Product } from '../../models/order.model';

@Component({
  selector: 'app-order-capture',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="card">
      <h2>Capture New Order</h2>

      @if (errorMessage()) {
        <div class="alert alert-error">{{ errorMessage() }}</div>
      }

      @if (createdOrder()) {
        <div class="alert alert-success">
          Order created! ID: <strong>{{ createdOrder()!.id }}</strong>
        </div>
      }

      <form [formGroup]="orderForm" (ngSubmit)="onSubmit()">
        <div class="grid-2">
          <div class="field">
            <label for="customerReference">Customer Reference *</label>
            <input
              id="customerReference"
              type="text"
              formControlName="customerReference"
              placeholder="e.g., CUST-2026-001"
            />
            @if (orderForm.get('customerReference')?.touched && orderForm.get('customerReference')?.invalid) {
              <small class="error">Customer reference is required.</small>
            }
          </div>

          <div class="field">
            <label for="idempotencyKey">Idempotency Key (Optional)</label>
            <div class="inline-group">
              <input
                id="idempotencyKey"
                type="text"
                formControlName="idempotencyKey"
                placeholder="Unique request key"
              />
              <button type="button" class="btn btn-secondary" (click)="generateKey()">Generate</button>
            </div>
          </div>
        </div>

        <div class="items-header">
          <h3>Order Line Items</h3>
          <button type="button" class="btn btn-secondary" (click)="addItem()">+ Add Item</button>
        </div>

        <div formArrayName="items">
          @for (item of items.controls; track item; let i = $index) {
            <div [formGroupName]="i" class="item-row">
              <select formControlName="sku">
                @for (product of products(); track product.sku) {
                  <option [value]="product.sku">
                    {{ product.sku }} — {{ product.name }} ({{ product.unitPrice | currency }})
                  </option>
                }
              </select>

              <input type="number" formControlName="quantity" min="1" />

              <span class="unit-price">
                {{ getUnitPrice(item.get('sku')?.value) | currency }}
              </span>

              <span class="line-total">
                {{ (getUnitPrice(item.get('sku')?.value) * (item.get('quantity')?.value || 0)) | currency }}
              </span>

              <button type="button" (click)="removeItem(i)" [disabled]="items.length === 1">
                Remove
              </button>
            </div>
          }
        </div>

        <div class="form-footer">
          <div class="grand-total">
            Order Total: <strong>{{ grandTotal | currency }}</strong>
          </div>
          <button type="submit" class="btn btn-primary" [disabled]="orderForm.invalid || submitting()">
            {{ submitting() ? 'Submitting...' : 'Submit Order' }}
          </button>
        </div>
      </form>
    </div>
  `,
  styles: [`
    h2 { margin-top: 0; font-size: 1.25rem; }
    h3 { margin: 0; font-size: 1rem; }
    label { display: block; font-size: 0.8rem; font-weight: 600; margin-bottom: 0.25rem; color: #374151; }
    .grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 1.25rem; }
    .inline-group { display: flex; gap: 0.5rem; }
    .items-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.75rem; padding-top: 0.75rem; border-top: 1px solid #e5e7eb; }
    .item-row { display: grid; grid-template-columns: 1.1fr 2fr 0.7fr 1fr 1fr auto; gap: 0.75rem; align-items: end; margin-bottom: 0.75rem; padding: 0.75rem; background: #f9fafb; border-radius: 6px; }
    .line-total { display: flex; flex-direction: column; font-size: 0.85rem; padding-bottom: 0.4rem; }
    .form-footer { display: flex; justify-content: space-between; align-items: center; margin-top: 1.25rem; padding-top: 1rem; border-top: 1px solid #e5e7eb; }
    .grand-total { font-size: 1.1rem; }
    .error { color: #dc2626; font-size: 0.75rem; }
    .alert { padding: 0.75rem 1rem; border-radius: 6px; margin-bottom: 1rem; font-size: 0.875rem; }
    .alert-error { background: #fee2e2; color: #991b1b; }
    .alert-success { background: #dcfce7; color: #166534; }
    @media (max-width: 768px) {
      .grid-2, .item-row { grid-template-columns: 1fr; }
    }
  `]
})
export class OrderCaptureComponent implements OnInit {
  @Output() orderCreated = new EventEmitter<Order>();

  private readonly fb = inject(FormBuilder);
  private readonly orderService = inject(OrderService);

  products = signal<Product[]>([]);

  ngOnInit(): void {
    this.orderService.getProducts().subscribe({
      next: (list: Product[]) => {
        this.products.set(list);
        if (this.items.length === 0) {
          this.addItem();
        }
      },
      error: (err: unknown) => {
        console.error('Failed to load products', err);
      }
    });
  }

  submitting = signal(false);
  errorMessage = signal<string | null>(null);
  createdOrder = signal<Order | null>(null);

  orderForm: FormGroup = this.fb.group({
    customerReference: ['', [Validators.required, Validators.maxLength(100)]],
    idempotencyKey: [''],
    items: this.fb.array([this.createItemGroup()])
  });

  get items(): FormArray {
    return this.orderForm.get('items') as FormArray;
  }

  get grandTotal(): number {
    return this.items.controls.reduce((sum, ctrl) => {
      const qty = Number(ctrl.get('quantity')?.value || 0);
      const price = Number(ctrl.get('unitPrice')?.value || 0);
      return sum + qty * price;
    }, 0);
  }

  createItemGroup(): FormGroup {
    const defaultProduct = this.products()[0];
    return this.fb.group({
      sku: [defaultProduct?.sku ?? '', Validators.required],
      quantity: [1, [Validators.required, Validators.min(1)]]
    });
  }

  getUnitPrice(sku: string): number {
    return this.products().find(p => p.sku === sku)?.unitPrice ?? 0;
  }

  getOrderTotal(): number {
    return this.items.controls.reduce((sum, ctrl) => {
      const sku = ctrl.get('sku')?.value;
      const qty = Number(ctrl.get('quantity')?.value || 0);
      return sum + this.getUnitPrice(sku) * qty;
    }, 0);
  }


  addItem(): void {
    this.items.push(this.createItemGroup());
  }

  removeItem(index: number): void {
    if (this.items.length > 1) {
      this.items.removeAt(index);
    }
  }

  getLineTotal(index: number): number {
    const group = this.items.at(index);
    return Number(group.get('quantity')?.value || 0) * Number(group.get('unitPrice')?.value || 0);
  }

  generateKey(): void {
    this.orderForm.patchValue({ idempotencyKey: crypto.randomUUID() });
  }

  onSubmit(): void {
    if (this.orderForm.invalid) {
      this.orderForm.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);
    this.createdOrder.set(null);

    const raw = this.orderForm.value;
    const payload: CreateOrderRequest = {
      customerReference: raw.customerReference,
      idempotencyKey: raw.idempotencyKey || undefined,
      items: raw.items
    };

    this.orderService.createOrder(payload).subscribe({
      next: (order) => {
        this.submitting.set(false);
        this.createdOrder.set(order);
        this.orderCreated.emit(order);
        this.orderForm.reset({ customerReference: '', idempotencyKey: '' });
        this.items.clear();
        this.items.push(this.createItemGroup());
      },
      error: (err) => {
        this.submitting.set(false);
        this.errorMessage.set(err?.error?.detail || 'Failed to submit order. here');
      }
    });
  }
}
