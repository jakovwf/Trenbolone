import { Injectable, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { EMPTY, catchError, finalize, switchMap, tap } from 'rxjs';
import { CartService } from '../data-access/cart.store';
import { OrderService } from '../../orders/data-access/order.api';
import { PaymentService } from '../data-access/payment.api';
import { CreateOrderDto, DeliveryType } from '../../orders/models/order.models';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { ToastService } from '../../../shared/services/toast.service';
import { AuthService } from '../../../core/auth/auth-service';
import { StripePaymentService } from '../data-access/stripe-payment.service';



@Injectable()
export class CheckoutFacade implements OnInit, OnDestroy {

  private readonly authService = inject(AuthService);
  private readonly cartService = inject(CartService);
  private readonly orderService = inject(OrderService);
  private readonly paymentService = inject(PaymentService);
  private readonly router = inject(Router);
  private readonly toastService = inject(ToastService);
  private readonly stripePayment = inject(StripePaymentService);

  deliveryMethod = signal<'home' | 'gym'>('home');

  isLoading = signal(false);
  isPaying = signal(false);
  errorMessage = signal('');
  paymentReady = signal(false);
  clientSecret = signal<string | null>(null);
  paymentIntentId = signal<string | null>(null);

  currentUser = this.authService.currentUser;

  
  // adresa za dostavu — editabilna, autofil iz profila
  deliveryGrad = signal('');
  deliveryUlica = signal('');
  deliveryKucniBroj = signal('');

  addressValidationAttempted = signal(false);
  deliveryGradEditedAfterError = signal(false);
  deliveryUlicaEditedAfterError = signal(false);

  ngOnInit() {
    if (!this.authService.isLoggedIn()) {
      this.router.navigate(['/auth/login'], {
        queryParams: {
          from: 'cart',
          returnUrl: '/cart/delivery',
        },
      });
      return;
    }

    // autofil adrese iz profila
    const adresa = this.currentUser()?.adresa ?? '';
    const parts = adresa.split(',').map(p => p.trim());
    this.deliveryGrad.set(parts[0] ?? '');
    this.deliveryUlica.set(parts[1] ?? '');
    this.deliveryKucniBroj.set(parts[2] ?? '');
  }

  selectHomeDelivery() {
    this.deliveryMethod.set('home');
  }

  selectGymPickup() {
    this.deliveryMethod.set('gym');
    this.resetAddressValidationState();
  }

  getDeliveryAddress(): string {
    return [this.deliveryGrad(), this.deliveryUlica(), this.deliveryKucniBroj()]
      .map(p => p.trim())
      .filter(Boolean)
      .join(', ');
  }

  hasValidDeliveryAddress(): boolean {
    return this.deliveryGrad().trim().length > 0 && this.deliveryUlica().trim().length > 0;
  }

    hasAddressValidationError(): boolean {
    return this.addressValidationAttempted()
      && this.effectiveDeliveryMethod() === 'home'
      && !this.hasValidDeliveryAddress();
  }

  isGradInvalid(): boolean {
    return this.hasAddressValidationError()
      && !this.deliveryGrad().trim()
      && !this.deliveryGradEditedAfterError();
  }

  isUlicaInvalid(): boolean {
    return this.hasAddressValidationError()
      && !this.deliveryUlica().trim()
      && !this.deliveryUlicaEditedAfterError();
  }

  onDeliveryGradChange(value: string) {
    this.deliveryGrad.set(value);

    if (this.addressValidationAttempted()) {
      this.deliveryGradEditedAfterError.set(true);
    }
  }

  onDeliveryUlicaChange(value: string) {
    this.deliveryUlica.set(value);

    if (this.addressValidationAttempted()) {
      this.deliveryUlicaEditedAfterError.set(true);
    }
  }

  onDeliveryKucniBrojChange(value: string) {
    this.deliveryKucniBroj.set(value);
  }

  private resetAddressValidationState() {
    this.addressValidationAttempted.set(false);
    this.deliveryGradEditedAfterError.set(false);
    this.deliveryUlicaEditedAfterError.set(false);
  }

  getOrderTotal(): number {
    return this.cartService.checkoutTotalPriceWithTax();
  }

  getSubtotal(): number {
    return this.cartService.checkoutTotalPrice();
  }

  getEstimatedTax(): number {
    return this.cartService.checkoutTaxAmount();
  }

  backToCart() {
    this.cartService.clearBuyNowCheckout();

    this.router.navigate(['/cart']);
  }
  hasProductItems(): boolean {
  return this.cartService.getCheckoutItems().some((item) => item.type === 'product');
}

hasMembershipOnlyCart(): boolean {
  const items = this.cartService.getCheckoutItems();
  return items.length > 0 && items.every((item) => item.type === 'membership');
}

effectiveDeliveryMethod(): 'home' | 'gym' {
  if (!this.hasProductItems()) {
    return 'gym';
  }

  return this.deliveryMethod();
}
  continueToPayment() {
    if (this.paymentReady()) {
      return;
    }

    const user = this.currentUser();
    const checkoutItems = this.cartService.getCheckoutItems();

    this.errorMessage.set('');

    if (!user) {
      this.errorMessage.set('Morate biti ulogovani.');
      return;
    }

    if (checkoutItems.length === 0) {
      this.errorMessage.set('Korpa je prazna.');
      return;
    }

    if (this.effectiveDeliveryMethod() === 'home' && !this.hasValidDeliveryAddress()) {
      this.addressValidationAttempted.set(true);
      this.deliveryGradEditedAfterError.set(false);
      this.deliveryUlicaEditedAfterError.set(false);
        
      this.errorMessage.set('Grad i ulica su obavezni za kućnu dostavu. Unesite adresu ili izaberite preuzimanje u teretani.');
      return;
    }

this.resetAddressValidationState();

    const order: CreateOrderDto = {
      userId: user.id,
      deliveryType:
        this.effectiveDeliveryMethod() === 'home'
          ? DeliveryType.HomeDelivery
          : DeliveryType.GymPickup,
      paymentMethod: 'Stripe',
      orderItems: checkoutItems.map((item) => ({
        productId: item.type === 'product' ? item.id : null,
        membershipId: item.type === 'membership' ? item.id : null,
        quantity: item.quantity,
      })),
    };

    this.isLoading.set(true);

    this.orderService
      .createOrder(order)
      .pipe(
        switchMap((createdOrder) =>
          this.paymentService.createPaymentIntent(createdOrder.id)
        ),
        tap((paymentIntent) => {
          this.clientSecret.set(paymentIntent.clientSecret);
          this.paymentIntentId.set(paymentIntent.paymentIntentId);
          this.paymentReady.set(true);

          setTimeout(() => {
            void this.mountPaymentElement(paymentIntent.clientSecret);
          });
        }),
        catchError((error: HttpErrorResponse) => {
          const message = this.extractErrorMessage(error);
          this.errorMessage.set(message);
          this.toastService.error('Narudzbina nije spremna', message);
          return EMPTY;
        }),
        finalize(() => this.isLoading.set(false))
      )
      .subscribe();
  }

  private async mountPaymentElement(clientSecret: string) {
    const mounted = await this.stripePayment.mount(clientSecret, '#payment-element');

    if (!mounted) {
      this.errorMessage.set('Stripe nije učitan.');
    }
  }

  async pay() {
    const paymentIntentId = this.paymentIntentId();

    this.errorMessage.set('');

    if (!paymentIntentId) {
      this.errorMessage.set('Placanje nije spremno.');
      return;
    }

    this.isPaying.set(true);

    const result = await this.stripePayment.confirm(
      `${window.location.origin}/cart/confirmation`
    );

    if (result.kind !== 'success') {
      if (result.kind === 'validation-error') {
        this.errorMessage.set(this.translateStripeError(result.message));
        this.isPaying.set(false);
        return;
      }

      await this.router.navigate(['/cart/confirmation'], {
        queryParams: {
          payment_intent: paymentIntentId,
          redirect_status: 'failed',
        },
      });
      return;
    }

    await this.router.navigate(['/cart/confirmation'], {
      queryParams: {
        payment_intent: paymentIntentId,
        redirect_status: 'succeeded',
      },
    });
  }

  ngOnDestroy(): void {
    this.stripePayment.destroy();
  }

  private translateStripeError(message?: string): string {
    if (!message) {
      return 'Proverite podatke za plaćanje.';
    }

    const normalizedMessage = message.toLowerCase();

    if (normalizedMessage.includes('card number') && normalizedMessage.includes('incomplete')) {
      return 'Broj kartice nije kompletan.';
    }

    if (normalizedMessage.includes('expiration date') && normalizedMessage.includes('incomplete')) {
      return 'Datum isteka kartice nije kompletan.';
    }

    if (normalizedMessage.includes('security code') && normalizedMessage.includes('incomplete')) {
      return 'Sigurnosni kod kartice nije kompletan.';
    }

    if (normalizedMessage.includes('postal code') && normalizedMessage.includes('incomplete')) {
      return 'Postanski broj nije kompletan.';
    }

    if (normalizedMessage.includes('card number') && normalizedMessage.includes('invalid')) {
      return 'Broj kartice nije ispravan.';
    }

    return 'Proverite podatke za plaćanje.';
  }

  private extractErrorMessage(error: HttpErrorResponse): string {
    if (typeof error.error === 'string' && error.error.trim().length > 0) {
      return error.error;
    }

    const problemDetails = error.error as { detail?: string; title?: string } | null;
    if (problemDetails?.detail) {
      return problemDetails.detail;
    }

    if (problemDetails?.title) {
      return problemDetails.title;
    }

    if (error.status === 504) {
      return 'Backend nije odgovorio na vreme dok je pripremao Stripe plaćanje. Proverite backend logove za /api/Payment/create-intent.';
    }

    if (error.status > 0) {
      return `Došlo je do greške pri pripremi plaćanja. HTTP status: ${error.status}.`;
    }

    return 'Došlo je do greške pri pripremi plaćanja. Proverite internet vezu i backend servis.';
  }

  hasOnlyMembership(): boolean{
    const checkoutItems = this.cartService.getCheckoutItems();
    return checkoutItems.length === 1 && checkoutItems[0].type === 'membership'
  }
}
