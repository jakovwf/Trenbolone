import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../../environments/environment';
import { PaymentConfirmResponse, PaymentIntentResponse } from '../../orders/models/payment.models';

@Injectable({
  providedIn: 'root',
})
export class PaymentService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/Payment`;

  createPaymentIntent(orderId: number){
    return this.http.post<PaymentIntentResponse>(
      `${this.apiUrl}/create-intent`,
      { orderId }
    );
  }

  confirmPayment(paymentIntentId: string) {
    return this.http.post<PaymentConfirmResponse>(
      `${this.apiUrl}/confirm`,
      null,
      {
        params: { paymentIntentId },
      }
    );
  }

  markPaymentFailed(paymentIntentId: string) {
    return this.http.post<PaymentConfirmResponse>(
      `${this.apiUrl}/failed`,
      null,
      {
        params: { paymentIntentId },
      }
    );
  }
}
