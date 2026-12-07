import { Component, input, output } from '@angular/core';
import { CartItem } from '../models/cart-item.model';

@Component({
  selector: 'app-cart-item-quantity-control',
  imports: [],
  templateUrl: './cart-item-quantity-control.html',
  styleUrl: './cart-item-quantity-control.css',
})
export class CartItemQuantityControl {
    item = input.required<CartItem>();
    increment = output<void>();
    decrement = output<void>();
    remove = output<void>();
}
