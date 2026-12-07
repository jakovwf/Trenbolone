import { ChangeDetectorRef, Injectable, OnInit } from '@angular/core';
import { AdminOrder, AdminOrderService, OrderStatus } from '../data-access/admin-order.api';
import { ConfirmationDialogService } from '../../../shared/services/confirmation-dialog.service';

@Injectable()
export class ManageOrdersFacade implements OnInit {
  orders: AdminOrder[] = [];
  selectedStatus: OrderStatus | 'All' = 'All';
  statusDrafts: Record<number, OrderStatus> = {};
  isLoading = false;
  actionId: number | null = null;
  errorMessage: string | null = null;
  successMessage: string | null = null;
  page = 1;
  readonly pageSize = 20;

  readonly statuses: (OrderStatus | 'All')[] = [
    'All',
    'Pending',
    'Confirmed',
    'Delivered',
    'Cancelled',
  ];

  constructor(
    private orderService: AdminOrderService,
    private cdr: ChangeDetectorRef,
    private confirmation: ConfirmationDialogService
  ) {}

  ngOnInit(): void {
    this.loadOrders();
  }

  get filteredOrders(): AdminOrder[] {
    if (this.selectedStatus === 'All') {
      return this.orders;
    }

    return this.orders.filter(order => order.orderStatus === this.selectedStatus);
  }

  get pagedOrders(): AdminOrder[] {
    const start = (this.page - 1) * this.pageSize;
    return this.filteredOrders.slice(start, start + this.pageSize);
  }

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.filteredOrders.length / this.pageSize));
  }

  get pendingCount(): number {
    return this.orders.filter(order => order.orderStatus === 'Pending').length;
  }

  get revenueTotal(): number {
    return this.orders
      .filter(order => order.orderStatus === 'Confirmed' || order.orderStatus === 'Delivered')
      .reduce((sum, order) => sum + order.totalPrice, 0);
  }

  loadOrders(): void {
    this.isLoading = true;
    this.errorMessage = null;
    this.successMessage = null;
    this.cdr.detectChanges();

    this.orderService.getAll().subscribe({
      next: orders => {
        this.orders = orders;
        this.page = Math.min(this.page, this.totalPages);
        this.statusDrafts = {};
        for (const order of orders) {
          this.statusDrafts[order.id] = order.orderStatus;
        }
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Orders load error:', err);
        this.errorMessage = 'Greška pri učitavanju porudžbina.';
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  changeFilter(status: OrderStatus | 'All'): void {
    this.selectedStatus = status;
    this.page = 1;
  }

  setPage(page: number): void {
    if (page < 1 || page > this.totalPages || page === this.page) return;
    this.page = page;
  }

  updateStatus(order: AdminOrder): void {
    const nextStatus = this.statusDrafts[order.id];

    this.actionId = order.id;
    this.errorMessage = null;
    this.successMessage = null;
    this.cdr.detectChanges();

    this.orderService.updateStatus(order.id, nextStatus).subscribe({
      next: updated => {
        this.orders = this.orders.map(item => item.id === updated.id ? updated : item);
        this.page = Math.min(this.page, this.totalPages);
        this.statusDrafts[updated.id] = updated.orderStatus;
        this.successMessage = `Porudžbina ${updated.orderNumber} je ažurirana.`;
        this.actionId = null;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Order status update error:', err);
        this.errorMessage = 'Greška pri ažuriranju porudžbine.';
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }

  requestUpdateStatus(order: AdminOrder): void {
    if (this.statusDrafts[order.id] !== 'Cancelled' || order.orderStatus === 'Cancelled') {
      this.updateStatus(order);
      return;
    }

    this.confirmation.open({
      title: 'Otkazivanje porudžbine',
      message: `Da li ste sigurni da želite da otkažete porudžbinu „${order.orderNumber}“?`,
      onConfirm: () => this.updateStatus(order),
    });
  }

  statusLabel(status: OrderStatus | 'All'): string {
    const labels: Record<OrderStatus | 'All', string> = {
      All: 'Sve',
      Pending: 'Na čekanju',
      Confirmed: 'Potvrđena',
      Delivered: 'Isporučena',
      Cancelled: 'Otkazana',
    };

    return labels[status];
  }

  statusClass(status: OrderStatus): string {
    const classes: Record<OrderStatus, string> = {
      Pending: 'status-pending',
      Confirmed: 'status-confirmed',
      Delivered: 'status-delivered',
      Cancelled: 'status-cancelled',
    };

    return classes[status];
  }

  formatMoney(value: number): string {
    return new Intl.NumberFormat('sr-Latn-RS', {
      style: 'currency',
      currency: 'RSD',
      maximumFractionDigits: 0,
    }).format(value);
  }
}
