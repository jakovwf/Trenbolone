import { Component, inject, OnInit, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { OrderService } from '../../orders/data-access/order.api';
import { OrderResponse } from '../../orders/models/order.models';

@Component({
  selector: 'app-orders-page',
  standalone:true,
  imports: [DatePipe, DecimalPipe],
  templateUrl: './orders-page.html',
  styleUrl: './orders-page.css',
})
export class OrdersPage implements OnInit {
  private readonly orderService = inject(OrderService);

  orders = signal<OrderResponse[]>([]);
  isLoading = signal(true);
  errorMessage = signal<string | null>(null);
  page = signal(1);
  totalPages = signal(1);
  totalCount = signal(0);
  readonly pageSize = 10;
  statusLabels: Record<string, string> = {
  'Pending': 'Na čekanju',
  'Confirmed': 'Potvrđena',
  'Processing': 'U obradi',
  'Shipped': 'Poslato',
  'Delivered': 'Dostavljeno',
  'Cancelled': 'Otkazano',
  'Returned': 'Vraćeno'
};

paymentLabels: Record<string, string> = {
  'Stripe': 'Kartica',
  'Cash': 'Gotovina',
  'Card': 'Kartica'
};

  ngOnInit(): void {
    this.loadOrders();
  }

  get pageNumbers(): Array<number | 'ellipsis'> {
    const totalPages = this.totalPages();
    const currentPage = this.page();

    if (totalPages <= 7) {
      return Array.from({ length: totalPages }, (_, index) => index + 1);
    }

    const visible = [...new Set([1, currentPage - 1, currentPage, currentPage + 1, totalPages])]
      .filter(page => page >= 1 && page <= totalPages)
      .sort((a, b) => a - b);
    const pages: Array<number | 'ellipsis'> = [];

    visible.forEach((page, index) => {
      if (index > 0 && page - visible[index - 1] > 1) pages.push('ellipsis');
      pages.push(page);
    });

    return pages;
  }

  loadOrders(page = 1): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.orderService.getMyOrders(page, this.pageSize).subscribe({
      next: (response) => {
        this.orders.set(response.items);
        this.page.set(response.page);
        this.totalPages.set(Math.max(response.totalPages, 1));
        this.totalCount.set(response.totalCount);
        this.isLoading.set(false);
      },
      error: (err) => {
        console.error('Greska pri ucitavanju Porudžbina:', err);
        this.errorMessage.set('Greška pri učitavanju porudžbina.');
        this.isLoading.set(false);
      },
    });
  }

  setPage(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.page() || this.isLoading()) return;
    this.loadOrders(page);
  }
}
