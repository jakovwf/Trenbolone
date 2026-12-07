import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { CartItem } from '../models/cart-item.model';
import { CartService } from './cart.store';

describe('CartService', () => {
  let service: CartService;

  const product: Omit<CartItem, 'quantity'> = {
    id: 1,
    type: 'product',
    name: 'Whey',
    price: 1000,
    stockQuantity: 2,
  };

  const membership: Omit<CartItem, 'quantity'> = {
    id: 2,
    type: 'membership',
    name: 'Mesecna',
    price: 3000,
    stockQuantity: 1,
  };

  beforeEach(() => {
    localStorage.clear();
    vi.spyOn(console, 'log').mockImplementation(() => undefined);

    TestBed.configureTestingModule({
      providers: [CartService, provideHttpClient()],
    });

    service = TestBed.inject(CartService);
  });

  afterEach(() => {
    localStorage.clear();
    vi.restoreAllMocks();
  });

  it('starts with cart loaded from localStorage', () => {
    localStorage.setItem('cart', JSON.stringify([{ ...product, quantity: 1 }]));
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [CartService, provideHttpClient()],
    });

    const freshService = TestBed.inject(CartService);

    expect(freshService.cartItems()).toEqual([{ ...product, quantity: 1 }]);
  });

  it('adds new item and persists cart', () => {
    expect(service.addItem(product)).toBe(true);

    expect(service.cartItems()).toEqual([{ ...product, quantity: 1 }]);
    expect(JSON.parse(localStorage.getItem('cart') ?? '[]')).toEqual([{ ...product, quantity: 1 }]);
  });

  it('increments existing item without exceeding stock', () => {
    expect(service.addItem(product)).toBe(true);
    expect(service.addItem(product)).toBe(true);
    expect(service.addItem(product)).toBe(false);

    expect(service.cartItems()[0].quantity).toBe(2);
  });

  it('decreases quantity and removes item at zero', () => {
    service.addItem(product, 2);

    service.decreaseQuantity(1, 'product');
    expect(service.cartItems()[0].quantity).toBe(1);

    service.decreaseQuantity(1, 'product');
    expect(service.cartItems()).toEqual([]);
  });

  it('calculates total price and item count', () => {
    service.addItem(product, 2);
    service.addItem({ id: 2, type: 'membership', name: 'Monthly', price: 3000 }, 1);

    expect(service.numberOfItems()).toBe(2);
    expect(service.totalPrice()).toBe(5000);
  });

  it('clears memberships while keeping products in cart', () => {
    service.addItem(product);
    service.addItem(membership);

    service.clearMemberships();

    expect(service.cartItems()).toEqual([{ ...product, quantity: 1 }]);
    expect(JSON.parse(localStorage.getItem('cart') ?? '[]')).toEqual([{ ...product, quantity: 1 }]);
  });

  it('starts buy now checkout without changing cart', () => {
    service.addItem(product);

    service.startBuyNow(membership);

    expect(service.cartItems()).toEqual([{ ...product, quantity: 1 }]);
    expect(service.getCheckoutItems()).toEqual([{ ...membership, quantity: 1 }]);
    expect(service.checkoutTotalPrice()).toBe(3000);
    expect(service.isBuyNowCheckout()).toBe(true);
  });

  it('clears buy now checkout and falls back to cart checkout', () => {
    service.addItem(product);
    service.startBuyNow(membership);

    service.clearBuyNowCheckout();

    expect(service.getCheckoutItems()).toEqual([{ ...product, quantity: 1 }]);
    expect(service.checkoutTotalPrice()).toBe(1000);
    expect(service.isBuyNowCheckout()).toBe(false);
  });
});

