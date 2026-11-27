import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { CreateOrderRequest, Order, Product, UpdateStatusRequest } from '../models/order.model';

@Injectable({ providedIn: 'root' })
export class OrderService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/orders';
  private readonly serviceUrl = 'http://localhost:5000/api';

  getRecentOrders(): Observable<Order[]> {
    return this.http.get<Order[]>(`${this.serviceUrl}/orders/recent`);
  }

  createOrder(payload: CreateOrderRequest): Observable<Order> {
    return this.http.post<Order>(`${this.serviceUrl}/orders`, payload);
  }

  getOrderById(id: string): Observable<Order> {
    return this.http.get<Order>(`${this.serviceUrl}/orders/${id}`);
  }

  updateStatus(id: string, payload: UpdateStatusRequest): Observable<Order> {
    return this.http.patch<Order>(`${this.serviceUrl}/orders/${id}/status`, payload);
  }

  getProducts(): Observable<Product[]> {
    return this.http.get<Product[]>(`${this.serviceUrl}/products`);
  }
}
