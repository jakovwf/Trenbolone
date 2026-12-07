import { Injectable } from '@angular/core';
import { loadStripe, Stripe, StripeElements, StripePaymentElement } from '@stripe/stripe-js';
import { environment } from '../../../../environments/environment';

export type StripeConfirmationResult =
  | { kind: 'success' }
  | { kind: 'failed' }
  | { kind: 'validation-error'; message?: string };

@Injectable()
export class StripePaymentService {
  private readonly stripePromise = loadStripe(environment.stripePublishableKey, { developerTools: {
    assistant: {
      enabled: false,
    },
  },});
  private stripe: Stripe | null = null;
  private elements: StripeElements | null = null;
  private paymentElement: StripePaymentElement | null = null;

  async mount(clientSecret: string, selector: string): Promise<boolean> {
    this.stripe = await this.stripePromise;

    if (!this.stripe) return false;

    this.paymentElement?.destroy();
    this.elements = this.stripe.elements({ clientSecret });
    this.paymentElement = this.elements.create('payment');
    this.paymentElement.mount(selector);
    return true;
  }

  async confirm(returnUrl: string): Promise<StripeConfirmationResult> {
    if (!this.stripe || !this.elements) return { kind: 'failed' };

    const result = await this.stripe.confirmPayment({
      elements: this.elements,
      confirmParams: { return_url: returnUrl },
      redirect: 'if_required',
    });

    if (result.error) {
      return result.error.type === 'validation_error'
        ? { kind: 'validation-error', message: result.error.message }
        : { kind: 'failed' };
    }

    return result.paymentIntent?.status === 'succeeded'
      ? { kind: 'success' }
      : { kind: 'failed' };
  }

  destroy(): void {
    this.paymentElement?.destroy();
    this.paymentElement = null;
    this.elements = null;
    this.stripe = null;
  }
}
