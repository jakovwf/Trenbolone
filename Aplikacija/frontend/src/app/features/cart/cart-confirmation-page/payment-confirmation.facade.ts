import { Injectable, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { catchError, map, of, switchMap } from 'rxjs';
import { AuthService } from '../../../core/auth/auth-service';
import { CartService } from '../data-access/cart.store';
import { PaymentService } from '../data-access/payment.api';
import { ToastService } from '../../../shared/services/toast.service';

type PaymentResultStatus = 'verifying' | 'success' | 'failed' | 'unknown';

@Injectable()
export class PaymentConfirmationFacade implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly authService = inject(AuthService);
  private readonly cartService = inject(CartService);
  private readonly paymentService = inject(PaymentService);
  private readonly toastService = inject(ToastService);

  status = signal<PaymentResultStatus>('verifying');
  paymentIntentId = signal<string | null>(null);

  ngOnInit() {
    const paymentIntentId = this.route.snapshot.queryParamMap.get('payment_intent');
    const redirectStatus = this.route.snapshot.queryParamMap.get('redirect_status');

    this.paymentIntentId.set(paymentIntentId);

    if (!paymentIntentId) {
      this.status.set('unknown');
      return;
    }

    this.confirmPayment(paymentIntentId, redirectStatus);
  }

  private confirmPayment(paymentIntentId: string, redirectStatus: string | null) {
    const isBuyNowCheckout = this.cartService.isBuyNowCheckout();

    this.paymentService.confirmPayment(paymentIntentId).pipe(
      switchMap(response => {
        return this.authService.refreshCurrentUser().pipe(
          map(() => response),
          catchError(err => {
            console.error('Current user refresh after payment confirmation failed:', err);
            return of(response);
          })
        );
      })
    ).subscribe({
      next: () => {
        if (isBuyNowCheckout) {
          this.cartService.clearBuyNowCheckout();
        } else {
          this.cartService.clearCart();
        }

        this.status.set('success');
      },
      error: () => {
        if (redirectStatus === 'failed' || redirectStatus === 'canceled') {
          this.markPaymentFailed(paymentIntentId);
          return;
        }

        this.toastService.error(
          'Plaćanje nije potvrđeno',
          'Proizvodi možda više nisu dostupni u traženoj količini.'
        );
        this.status.set('failed');
      },
    });
  }

  private markPaymentFailed(paymentIntentId: string) {
    this.paymentService.markPaymentFailed(paymentIntentId).subscribe({
      next: () =>{ 
        this.status.set('failed');
      },
      error: () => {
        this.status.set('failed');
      },
    });
  }
}
