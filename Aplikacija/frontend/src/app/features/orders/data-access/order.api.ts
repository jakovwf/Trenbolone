import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../../environments/environment';
import { CreateOrderDto, OrderResponse } from '../models/order.models';

export interface PagedOrdersResponse {
  items: OrderResponse[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

@Injectable({
  providedIn: 'root',
})
export class OrderService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/Order`;

  createOrder(order: CreateOrderDto) {
    return this.http.post<OrderResponse>(this.apiUrl, order);
  }

  getMyOrders(page = 1, pageSize = 10) {
    return this.http.get<PagedOrdersResponse>(`${environment.apiUrl}/User/my-orders`, {
      params: { page, pageSize },
    });
  }
}
