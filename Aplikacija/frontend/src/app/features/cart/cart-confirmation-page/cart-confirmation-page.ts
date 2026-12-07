import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PaymentConfirmationFacade } from './payment-confirmation.facade';

@Component({ selector: 'app-cart-confirmation-page', imports: [RouterLink], templateUrl: './cart-confirmation-page.html', styleUrl: './cart-confirmation-page.css' })
export class CartConfirmationPage extends PaymentConfirmationFacade {}
