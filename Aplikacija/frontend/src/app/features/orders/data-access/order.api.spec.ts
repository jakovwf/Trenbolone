import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { OrderService } from './order.api';
import { DeliveryType, OrderResponse } from '../models/order.models';
import { environment } from '../../../../environments/environment';

describe('OrderService', () => {
  let service: OrderService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [OrderService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(OrderService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('posts order creation payload to Order endpoint', () => {
    const payload = {
      userId: 7,
      orderItems: [{ productId: 3, membershipId: null, quantity: 2 }],
      deliveryType: DeliveryType.HomeDelivery,
      paymentMethod: 'Stripe' as const,
    };
    const response: OrderResponse = {
      id: 11,
      orderNumber: 'ORD-11',
      userId: 7,
      userName: 'Ana',
      orderItems: [],
      orderStatus: 'Pending',
      deliveryType: 'HomeDelivery',
      paymentMethod: 'Stripe',
      totalPrice: 2000,
      createdAt: '2026-01-01T00:00:00',
    };

    service.createOrder(payload).subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(`${environment.apiUrl}/Order`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush(response);
  });

  it('gets current user orders with paging params', () => {
    const response = {
      items: [],
      page: 2,
      pageSize: 10,
      totalCount: 12,
      totalPages: 2,
    };

    service.getMyOrders(2, 10).subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(request =>
      request.url === `${environment.apiUrl}/User/my-orders` &&
      request.params.get('page') === '2' &&
      request.params.get('pageSize') === '10'
    );
    expect(req.request.method).toBe('GET');
    req.flush(response);
  });
});

