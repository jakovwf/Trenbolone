import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/auth/auth-service';
import { CartService } from '../data-access/cart.store';

import { CartPage } from './cart-page';
import { ToastService } from '../../../shared/services/toast.service';

describe('CartPage', () => {
  let component: CartPage;
  let fixture: ComponentFixture<CartPage>;
  let authService: { isLoggedIn: ReturnType<typeof vi.fn> };
  let router: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    authService = {
      isLoggedIn: vi.fn(() => true),
    };
    router = {
      navigate: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [CartPage],
      providers: [
        { provide: AuthService, useValue: authService },
        { provide: Router, useValue: router },
        {
          provide: CartService,
          useValue: {
            cartItems: signal([]),
            clearCart: vi.fn(),
            numberOfItems: vi.fn(() => 0),
            totalPrice: vi.fn(() => 0),
            taxAmount: vi.fn(() => 0),
            totalPriceWithTax: vi.fn(() => 0),
            increseQuantity: vi.fn(() => true),
            decreaseQuantity: vi.fn(),
            removeItem: vi.fn(),
          },
        },
        { provide: ToastService, useValue: { error: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CartPage);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('redirects anonymous users to login with cart return url', () => {
    authService.isLoggedIn.mockReturnValue(false);
    vi.spyOn(component, 'numberOfItems').mockReturnValue(1);

    component.goToDelivery();

    expect(router.navigate).toHaveBeenCalledWith(['/auth/login'], {
      queryParams: {
        from: 'cart',
        returnUrl: '/cart/delivery',
      },
    });
  });

  it('opens delivery page when user is logged in', () => {
    authService.isLoggedIn.mockReturnValue(true);
    vi.spyOn(component, 'numberOfItems').mockReturnValue(1);

    component.goToDelivery();

    expect(router.navigate).toHaveBeenCalledWith(['/cart/delivery']);
  });
});
