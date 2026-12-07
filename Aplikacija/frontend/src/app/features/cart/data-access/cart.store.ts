import { Injectable, signal } from '@angular/core';
import { CartItem } from '../models/cart-item.model';

@Injectable({
  providedIn: 'root',
})
export class CartService {

  private readonly buyNowCheckoutKey = 'buyNowCheckoutItem';
  private readonly taxRate = 0.02;

  cartItems = signal<CartItem[]>(this.loadCart())
  private buyNowCheckoutItem = signal<CartItem | null>(this.loadBuyNowCheckoutItem());

  private setCart(newCart : CartItem[]){
    this.cartItems.set(newCart)
    localStorage.setItem('cart', JSON.stringify(this.cartItems()))
  }


  private loadCart() : CartItem[] {
    const cart = localStorage.getItem('cart');

    if (!cart) {
      return [];
    }

    try {
      return JSON.parse(cart);
    } catch {
      localStorage.removeItem('cart');
      return [];
    }
  }

  private loadBuyNowCheckoutItem(): CartItem | null {
    const item = localStorage.getItem(this.buyNowCheckoutKey);

    if (!item) {
      return null;
    }

    try {
      return JSON.parse(item);
    } catch {
      localStorage.removeItem(this.buyNowCheckoutKey);
      return null;
    }
  }

  clearCart(){
    this.setCart([]);
  }

  clearMemberships() {
    this.setCart(this.cartItems().filter(item => item.type !== 'membership'));

    if (this.buyNowCheckoutItem()?.type === 'membership') {
      this.clearBuyNowCheckout();
    }
  }

  addItem(item: Omit<CartItem, 'quantity'>, quantity=1): boolean {
    const existingItem = this.cartItems().find(
      cartItem => cartItem.id === item.id && cartItem.type === item.type
    )
    const currentQuantity = existingItem?.quantity ?? 0;

    if (item.stockQuantity !== undefined && currentQuantity + quantity > item.stockQuantity) {
      return false;
    }

    let updatedCart: CartItem[];

    if(existingItem){
      updatedCart = this.cartItems().map(cartItem =>
        cartItem.id === item.id && cartItem.type === item.type 
        ? { ...cartItem, quantity: cartItem.quantity+ quantity} 
        : cartItem
      )
    } else {
      updatedCart = [
        ...this.cartItems(),
        {
          ...item,
          quantity,
        },
      ];
    }

    this.setCart(updatedCart);
    return true;
  }

  removeItem(id: number, type: CartItem['type']) {

    const updatedCart = this.cartItems().filter( 
      item => 
        !(item.id === id && item.type == type)
    )

    this.setCart(updatedCart)
  }

  increseQuantity(id: number, type: CartItem['type']): boolean {
      const cartItem = this.cartItems().find(
        item => item.id === id && item.type === type
      );

      if (!cartItem) {
        return false;
      }

      if (cartItem.stockQuantity !== undefined && cartItem.quantity + 1 > cartItem.stockQuantity) {
        return false;
      }

      const updatedCart = this.cartItems().map(
        item =>
          item.id === id && item.type === type
          ? { ...item, quantity: item.quantity + 1} 
          : item
      )

      this.setCart(updatedCart)
      return true;
  }
    
  decreaseQuantity(id: number, type: CartItem['type']) {
    const updatedCart = this.cartItems()
      .map(item =>
        item.id === id && item.type === type
          ? { ...item, quantity: item.quantity - 1 }
          : item
      )
      .filter(item => item.quantity > 0);

    this.setCart(updatedCart);
  }

  numberOfItems() : number{
    return this.cartItems().length;
  }

  totalPrice(): number {
  return this.cartItems().reduce(
    (total, item) => total + item.price * item.quantity,
    0
  );
}

  taxAmount(): number {
    return this.totalPrice() * this.taxRate;
  }

  totalPriceWithTax(): number {
    return this.totalPrice() + this.taxAmount();
  }


  startBuyNow(item: Omit<CartItem, 'quantity'>) {
    const checkoutItem = {
      ...item,
      quantity: 1,
    };

    this.buyNowCheckoutItem.set(checkoutItem);
    localStorage.setItem(this.buyNowCheckoutKey, JSON.stringify(checkoutItem));
  }

  getCheckoutItems(): CartItem[] {
    const buyNowItem = this.buyNowCheckoutItem();
    return buyNowItem ? [buyNowItem] : this.cartItems();
  }

  checkoutTotalPrice(): number {
    return this.getCheckoutItems().reduce(
      (total, item) => total + item.price * item.quantity,
      0
    );
  }

  checkoutTaxAmount(): number {
    return this.checkoutTotalPrice() * this.taxRate;
  }

  checkoutTotalPriceWithTax(): number {
    return this.checkoutTotalPrice() + this.checkoutTaxAmount();
  }

  isBuyNowCheckout(): boolean {
    return this.buyNowCheckoutItem() !== null;
  }

  clearBuyNowCheckout() {
    this.buyNowCheckoutItem.set(null);
    localStorage.removeItem(this.buyNowCheckoutKey);
  }
}
