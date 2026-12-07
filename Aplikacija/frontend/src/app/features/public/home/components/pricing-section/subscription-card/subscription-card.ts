import { Component, input, output } from '@angular/core';
import { UiButton } from '../../../../../../shared/components/ui-button/ui-button';

@Component({
  selector: 'app-subscription-card',
  imports: [UiButton],
  templateUrl: './subscription-card.html',
  styleUrl: './subscription-card.css',
})
export class SubscriptionCard {
  variant = input<'normal' | 'popular'>('normal');
  name = input('');
  price = input('');
  currency = input('RSD');
  period = input('');
  description = input('');
  pros = input<string[]>([]);
  cons = input<string[]>([]);
  btnText = input<string>();
  selected = output<void>();
}
