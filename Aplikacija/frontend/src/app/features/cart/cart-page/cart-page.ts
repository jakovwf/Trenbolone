import { Component, inject } from '@angular/core';
import { CartService } from '../data-access/cart.store';
import { CartItemComponent } from '../cart-item/cart-item';
import { UiButton } from "../../../shared/components/ui-button/ui-button";
import { Router } from "@angular/router";
import { RsdPipe } from '../../../shared/pipes/rsd.pipe';
import { AuthService } from '../../../core/auth/auth-service';
import { CartItem } from '../models/cart-item.model';
import { ToastService } from '../../../shared/services/toast.service';

@Component({
  selector: 'app-cart-page',
  imports: [CartItemComponent, UiButton, RsdPipe],
  templateUrl: './cart-page.html',
  styleUrl: './cart-page.css',
})
export class CartPage {
  private readonly cartService = inject(CartService);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  private readonly toastService = inject(ToastService);

  cartItems = this.cartService.cartItems;

  getCartItems() {
    return this.cartItems();
  }

  clearCart() {
    this.cartService.clearCart();
  }

  increment(item: CartItem): void {
    if (!this.cartService.increseQuantity(item.id, item.type)) {
      const detail = item.stockQuantity === undefined
        ? 'Nije moguće dodati još ovaj proizvod.'
        : `Dostupno: ${item.stockQuantity} kom.`;
      this.toastService.error('Nema dovoljno na stanju', detail);
    }
  }

  decrement(item: CartItem): void {
    this.cartService.decreaseQuantity(item.id, item.type);
  }

  remove(item: CartItem): void {
    this.cartService.removeItem(item.id, item.type);
  }

  numberOfItems() {
    return this.cartService.numberOfItems();
  }

  getTotalPrice() {
    return this.cartService.totalPrice();
  }

  getSubtotal() {
    return this.getTotalPrice();
  }

  getEstimatedTax() {
    return this.cartService.taxAmount();
  }

  getOrderTotal() {
    return this.cartService.totalPriceWithTax();
  }

  goToDelivery() {
    if (this.numberOfItems() === 0) {
      return;
    }

    if (!this.authService.isLoggedIn()) {
      this.router.navigate(['/auth/login'], {
        queryParams: {
          from: 'cart',
          returnUrl: '/cart/delivery',
        },
      });

      return;
    }

    this.router.navigate(['/cart/delivery']);
  }
}
