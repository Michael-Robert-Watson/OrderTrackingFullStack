import { Component, EventEmitter, OnInit, Output, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormArray, FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { OrderService } from '../../services/order.service';
import { CreateOrderRequest, Customer, Order, Product } from '../../models/order.model';

@Component({
  selector: 'app-order-capture',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  styles: [`
    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(15, 23, 42, 0.55);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
    }

    .modal-dialog {
      background: #fff;
      border-radius: 8px;
      padding: 1.5rem;
      width: min(520px, 92vw);
      max-height: 85vh;
      overflow-y: auto;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.2);
    }

    .customer-list {
      list-style: none;
      padding: 0;
      margin: 0.75rem 0;
      max-height: 200px;
      overflow-y: auto;
    }

    .customer-list li {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 0.5rem 0;
      border-bottom: 1px solid #e2e8f0;
    }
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
  `],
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

      <div class="customer-picker">
        <label>Customer</label>
        @if (selectedCustomer(); as cust) {
          <div class="selected-customer-card">
            <div>
              <strong>{{ cust.name }}</strong>
              <span class="muted"> ({{ cust.email }})</span>
            </div>
            <button type="button" (click)="openCustomerModal()">Change Customer</button>
          </div>
        } @else {
          <button type="button" class="btn-secondary" (click)="openCustomerModal()">
            + Search or Create Customer
          </button>
        }
      </div>

      <!-- Popup Modal -->
      @if (isCustomerModalOpen()) {
        <div class="modal-backdrop" (click)="closeCustomerModal()">
          <div class="modal-dialog" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h3>Select or Create Customer</h3>
              <button type="button" (click)="closeCustomerModal()">✕</button>
            </div>

            @if (modalError()) {
              <p class="error-banner">{{ modalError() }}</p>
            }

            <!-- 1. Search Existing Customers -->
            <input
              type="text"
              placeholder="Search by customer name or email..."
              [value]="customerSearchTerm()"
              (input)="runCustomerSearch($any($event.target).value)"
            />

            <ul class="customer-list">
              @for (c of customerResults(); track c.id) {
                <li>
                  <div>
                    <strong>{{ c.name }}</strong><br />
                    <small>{{ c.email }}</small>
                  </div>
                  <button type="button" (click)="selectCustomer(c)">Select</button>
                </li>
              } @empty {
                <li class="muted">No matching customers found.</li>
              }
            </ul>

            <hr />

            <!-- 2. Quick-Create New Customer -->
            <h4>Or Add New Customer</h4>
            <form [formGroup]="newCustomerForm" (ngSubmit)="saveNewCustomer()" class="new-customer-form">
              <input type="text" formControlName="name" placeholder="Customer / Company Name" />
              <input type="email" formControlName="email" placeholder="Email Address" />
              <button type="submit" [disabled]="newCustomerForm.invalid">
                Save &amp; Select Customer
              </button>
            </form>
          </div>
        </div>
      }

      <form [formGroup]="orderForm" (ngSubmit)="onSubmit()">
        <div class="grid-2">
          <div class="field">
            <label for="idempotencyKey">Idempotency Key</label>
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
          <label>
            Currency
            <select formControlName="currency">
              @for (curr of currencies; track curr) {
                <option [value]="curr">{{ curr }}</option>
              }
            </select>
          </label>
          <div class="form-row">
          <label>
            Order Notes (Optional)
            <textarea formControlName="notes" rows="2" placeholder="Special instructions or billing notes..." rows="2" cols="50"></textarea>
          </label>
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
            <!--Order Total: <strong>{{ grandTotal | currency }}</strong>-->
          </div>
          <button type="submit" class="btn btn-primary" [disabled]="orderForm.invalid || submitting()">
            {{ submitting() ? 'Submitting...' : 'Submit Order' }}
          </button>
        </div>
      </form>
    </div>
  `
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

  currencies = ['ZAR', 'USD', 'EUR', 'GBP'];

  orderForm = this.fb.group({
    customerId: ['', [Validators.required, Validators.maxLength(100)]],
    idempotencyKey: ['', [Validators.required]],
    currency: ['ZAR', [Validators.required, Validators.minLength(3), Validators.maxLength(3)]],
    notes: ['', Validators.maxLength(1000)],
    items: this.fb.array([])
  });

  isCustomerModalOpen = signal(false);
  customerSearchTerm = signal('');
  customerResults = signal<Customer[]>([]);
  selectedCustomer = signal<Customer | null>(null);
  modalError = signal<string | null>(null);

  newCustomerForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(150)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(200)]]
  });

  openCustomerModal(): void {
    this.modalError.set(null);
    this.isCustomerModalOpen.set(true);
    this.runCustomerSearch('');
  }

  closeCustomerModal(): void {
    this.isCustomerModalOpen.set(false);
  }

  runCustomerSearch(term: string): void {
    this.customerSearchTerm.set(term);
    this.orderService.searchCustomers(term).subscribe({
      next: (list: Customer[]) => this.customerResults.set(list),
      error: () => this.modalError.set('Unable to search customers.')
    });
  }

  selectCustomer(customer: Customer): void {
    this.selectedCustomer.set(customer);
    this.orderForm.patchValue({ customerId: customer.id });
    this.closeCustomerModal();
  }

  saveNewCustomer(): void {
    if (this.newCustomerForm.invalid) return;
    const { name, email } = this.newCustomerForm.getRawValue();

    this.orderService.createCustomer({ name: name!, email: email! }).subscribe({
      next: (created: Customer) => {
        this.newCustomerForm.reset();
        this.selectCustomer(created); // Immediately selects and closes popup
      },
      error: (err) => this.modalError.set(err?.error?.detail ?? 'Could not create customer.')
    });
  }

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
      customerId: raw.customerId ?? '',
      idempotencyKey: raw.idempotencyKey || undefined,
      currency: raw.currency ?? 'ZAR',
      items: (raw.items ?? []) as CreateOrderRequest['items'],
      notes: raw.notes || undefined
    };

    this.orderService.createOrder(payload).subscribe({
      next: (order) => {
        this.submitting.set(false);
        this.createdOrder.set(order);
        this.orderCreated.emit(order);
        this.orderForm.reset({ customerId: '', idempotencyKey: '', currency: 'ZAR' });
        this.items.clear();
        this.selectedCustomer.set(null);
        this.items.push(this.createItemGroup());
      },
      error: (err) => {
        this.submitting.set(false);
        this.errorMessage.set(err?.error?.detail || 'Failed to submit order.');
      }
    });
  }
}
