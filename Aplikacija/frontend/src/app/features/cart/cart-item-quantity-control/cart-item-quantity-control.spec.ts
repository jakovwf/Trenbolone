import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CartItemQuantityControl } from './cart-item-quantity-control';
import { CartItem } from '../models/cart-item.model';

describe('CartItemQuantityControl', () => {
  let component: CartItemQuantityControl;
  let fixture: ComponentFixture<CartItemQuantityControl>;
  const item: CartItem = {
    id: 1,
    type: 'product',
    name: 'Test item',
    price: 100,
    quantity: 1,
    stockQuantity: 10,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CartItemQuantityControl],
    }).compileComponents();

    fixture = TestBed.createComponent(CartItemQuantityControl);
    fixture.componentRef.setInput('item', item);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
