import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RsdPipe } from '../../../shared/pipes/rsd.pipe';
import { StripePaymentService } from '../data-access/stripe-payment.service';
import { CheckoutFacade } from './checkout.facade';

@Component({ selector: 'app-cart-delivery-page', imports: [RsdPipe, FormsModule], templateUrl: './cart-delivery-page.html', styleUrl: './cart-delivery-page.css', providers: [StripePaymentService] })
export class CartDeliveryPage extends CheckoutFacade {}
