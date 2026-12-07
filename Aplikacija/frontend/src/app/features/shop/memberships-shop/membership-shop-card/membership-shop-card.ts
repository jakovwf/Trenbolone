import { Component, input, output } from '@angular/core';
import { RsdPipe } from '../../../../shared/pipes/rsd.pipe';
import { UiButton } from '../../../../shared/components/ui-button/ui-button';
import { Membership } from '../../models/membership.model';

@Component({
  selector: 'app-membership-shop-card',
  imports: [RsdPipe, UiButton],
  templateUrl: './membership-shop-card.html',
  styleUrl: './membership-shop-card.css',
})
export class MembershipShopCard {
  membership = input<Membership | undefined>(undefined);
  add = output<Membership>();
  buy = output<Membership>();

  addToCart(): void {
    const value = this.membership();
    if (value) this.add.emit(value);
  }

  buyNow(): void {
    const value = this.membership();
    if (value) this.buy.emit(value);
  }
}
