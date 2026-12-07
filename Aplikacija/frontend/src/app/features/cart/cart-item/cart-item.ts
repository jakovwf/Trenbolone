import { Component, input, output } from '@angular/core';
import { CartItem } from '../models/cart-item.model';
import { UiCard } from "../../../shared/components/ui-card/ui-card";
import { CartItemQuantityControl } from "../cart-item-quantity-control/cart-item-quantity-control";
import { RsdPipe } from '../../../shared/pipes/rsd.pipe';

@Component({
  selector: 'app-cart-item',
  imports: [UiCard, CartItemQuantityControl, RsdPipe],
  templateUrl: './cart-item.html',
  styleUrl: './cart-item.css',
})
export class CartItemComponent {
  item = input.required<CartItem>();
  increment = output<CartItem>();
  decrement = output<CartItem>();
  remove = output<CartItem>();

  finalPrice(){
    const cartItem = this.item()

    if(!cartItem) return 0

    return cartItem.price * cartItem.quantity
  }
}
