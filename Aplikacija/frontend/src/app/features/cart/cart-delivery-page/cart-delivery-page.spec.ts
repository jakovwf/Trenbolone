import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth-service';
import { CartService } from '../data-access/cart.store';
import { OrderService } from '../../orders/data-access/order.api';
import { PaymentService } from '../data-access/payment.api';
import { ToastService } from '../../../shared/services/toast.service';

import { CartDeliveryPage } from './cart-delivery-page';

describe('CartDeliveryPage', () => {
  let component: CartDeliveryPage;
  let fixture: ComponentFixture<CartDeliveryPage>;
  let authService: { isLoggedIn: ReturnType<typeof vi.fn>; currentUser: ReturnType<typeof signal> };
  let router: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    authService = {
      isLoggedIn: vi.fn(() => true),
      currentUser: signal(null),
    };
    router = {
      navigate: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [CartDeliveryPage],
      providers: [
        { provide: AuthService, useValue: authService },
        { provide: Router, useValue: router },
        {
          provide: CartService,
          useValue: {
            cartItems: signal([]),
            totalPrice: vi.fn(() => 0),
            checkoutTotalPrice: vi.fn(() => 0),
            checkoutTaxAmount: vi.fn(() => 0),
            checkoutTotalPriceWithTax: vi.fn(() => 0),
            getCheckoutItems: vi.fn(() => []),
            clearBuyNowCheckout: vi.fn(),
          },
        },
        {
          provide: OrderService,
          useValue: {
            createOrder: vi.fn(() => of({ id: 1 })),
          },
        },
        {
          provide: PaymentService,
          useValue: {
            createPaymentIntent: vi.fn(() => of({ clientSecret: 'secret', paymentIntentId: 'pi_1' })),
          },
        },
        {
          provide: ToastService,
          useValue: {
            error: vi.fn(),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CartDeliveryPage);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('redirects anonymous users to login with cart return url', () => {
    authService.isLoggedIn.mockReturnValue(false);

    component.ngOnInit();

    expect(router.navigate).toHaveBeenCalledWith(['/auth/login'], {
      queryParams: {
        from: 'cart',
        returnUrl: '/cart/delivery',
      },
    });
  });
});
