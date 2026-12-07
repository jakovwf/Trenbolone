import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

export type OrderStatus = 'Pending' | 'Confirmed' | 'Delivered' | 'Cancelled';

export interface AdminOrderItem {
  id: number;
  productId?: number;
  productName?: string;
  membershipId?: number;
  membershipName?: string;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
}

export interface AdminOrder {
  id: number;
  orderNumber: string;
  userId: number;
  userName?: string;
  orderItems: AdminOrderItem[];
  orderStatus: OrderStatus;
  deliveryType: string;
  paymentMethod?: string;
  totalPrice: number;
  createdAt: string;
}

const statusToApi: Record<OrderStatus, number> = {
  Pending: 0,
  Confirmed: 1,
  Delivered: 2,
  Cancelled: 3,
};

@Injectable({ providedIn: 'root' })
export class AdminOrderService {
  private readonly base = `${environment.apiUrl}/Order`;

  constructor(private http: HttpClient) {}

  getAll(): Observable<AdminOrder[]> {
    return this.http.get<AdminOrder[]>(this.base);
  }

  updateStatus(id: number, status: OrderStatus): Observable<AdminOrder> {
    return this.http.patch<AdminOrder>(`${this.base}/${id}/status`, {
      status: statusToApi[status],
    });
  }
}
