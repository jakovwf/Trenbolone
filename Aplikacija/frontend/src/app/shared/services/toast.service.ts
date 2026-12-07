import { Injectable, signal } from '@angular/core';

export type ToastVariant = 'success' | 'error' | 'info';

export interface ToastMessage {
  id: number;
  title: string;
  message?: string;
  variant: ToastVariant;
  iconClass: string;
}

@Injectable({
  providedIn: 'root',
})
export class ToastService {
  
  private readonly toastItems = signal<ToastMessage[]>([]);
  private readonly timers = new Map<number, ReturnType<typeof setTimeout>>();

  readonly toasts = this.toastItems.asReadonly();

  success(title: string, message?: string, iconClass = 'bi bi-cart-check'): void {
    this.show({ title, message, variant: 'success', iconClass });
  }
  error(title: string, message?: string, iconClass = 'bi bi-exclamation-triangle'): void {
    this.show({ title, message, variant: 'error', iconClass });
  }


  info(title: string, message?: string, iconClass = 'bi bi-info-circle'): void {
    this.show({ title, message, variant: 'info', iconClass });
  }

  dismiss(id: number): void {
    const timer = this.timers.get(id);

    if (timer) {
      clearTimeout(timer);
      this.timers.delete(id);
    }


    this.toastItems.update((toasts) => toasts.filter((toast) => toast.id !== id));
  }

  private show(toast: Omit<ToastMessage, 'id'>): void {

    const id = Date.now() + Math.floor(Math.random() * 1000);
    
    const nextToast: ToastMessage = {
      id,
      ...toast,
    };
    const currentToasts = this.toastItems();

    if (currentToasts.length >= 3) {
      this.dismiss(currentToasts[currentToasts.length - 1].id);
    }

    this.toastItems.update((toasts) => [nextToast, ...toasts].slice(0, 3));


    const timer = setTimeout(() => this.dismiss(id), 2800);
    this.timers.set(id, timer);
    
  }
}
