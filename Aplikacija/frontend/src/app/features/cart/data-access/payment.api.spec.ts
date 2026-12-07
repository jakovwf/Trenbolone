import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { PaymentService } from './payment.api';
import { environment } from '../../../../environments/environment';
import { PaymentConfirmResponse, PaymentIntentResponse } from '../../orders/models/payment.models';

describe('PaymentService', () => {
  let service: PaymentService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [PaymentService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(PaymentService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('creates payment intent with order id body', () => {
    const response: PaymentIntentResponse = {
      clientSecret: 'secret',
      paymentIntentId: 'pi_123',
      amountRsd: 1200,
      amountEur: 10,
      currency: 'eur',
    };

    service.createPaymentIntent(42).subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(`${environment.apiUrl}/Payment/create-intent`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ orderId: 42 });
    req.flush(response);
  });

  it('confirms payment using query param and null body', () => {
    const response: PaymentConfirmResponse = { message: 'ok' };

    service.confirmPayment('pi_123').subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(request => request.url === `${environment.apiUrl}/Payment/confirm`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toBeNull();
    expect(req.request.params.get('paymentIntentId')).toBe('pi_123');
    req.flush(response);
  });

  it('marks failed payment using failed endpoint', () => {
    const response: PaymentConfirmResponse = { message: 'failed' };

    service.markPaymentFailed('pi_failed').subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(request => request.url === `${environment.apiUrl}/Payment/failed`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toBeNull();
    expect(req.request.params.get('paymentIntentId')).toBe('pi_failed');
    req.flush(response);
  });
});

