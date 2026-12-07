import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiBadge } from '../../../../shared/components/ui-badge/ui-badge';
import { RsdPipe } from '../../../../shared/pipes/rsd.pipe';

@Component({
  selector: 'app-product-card',
  imports: [RouterLink, UiBadge, RsdPipe],
  templateUrl: './product-card.html',
  styleUrl: './product-card.css',
})
export class ProductCard {


    id = input<number>();
  name = input<string>('');
  slug  = input<string>('');
  price = input<number>(0);
  stockQuantity = input<number>();
  imageUrl = input<string>('');
  isActive = input<boolean>();
  categoryName  = input<string>('Bez kategorije');
  description = input<string>('');
  isNew = input<boolean>();
  sale = input<number>(0);

  salePrice(): number {
    return this.price() - (this.price() / 100 * this.sale());
  }
}
