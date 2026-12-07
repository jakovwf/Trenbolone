import { Component, inject, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { Product } from '../models/product.model';
import { ActivatedRoute, Router } from '@angular/router';
import { ProductService } from '../data-access/product.api';
import { UiBadge } from '../../../shared/components/ui-badge/ui-badge';
import { UiButton } from "../../../shared/components/ui-button/ui-button";
import { CartService } from '../../cart/data-access/cart.store';
import { RsdPipe } from '../../../shared/pipes/rsd.pipe';
import { ToastService } from '../../../shared/services/toast.service';

@Component({
  selector: 'app-product-page',
  imports: [UiBadge, UiButton, RsdPipe],
  templateUrl: './product-page.html',
  styleUrl: './product-page.css',
})
export class ProductPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly productService = inject(ProductService);
  private readonly cartService = inject(CartService);
  private readonly toastService = inject(ToastService);
  private readonly title = inject(Title);

  product = signal<Product | null>(null);
  isLoading = signal(true);
  isAddButtonDisabled = signal(false);

  ngOnInit() {
    this.route.paramMap.subscribe(params => {
      const slug = params.get('slug');

      if (!slug) {
        this.isLoading.set(false);
        return;
      }

      this.product.set(null);
      this.isLoading.set(true);

      this.productService.getBySlug(slug).subscribe({
        next: product => {
          this.product.set(product);
          this.isLoading.set(false);
          this.title.setTitle(`${product.name} | Trenbolone`);

          if (product.slug && product.slug !== slug) {
            this.router.navigate(['/shop', product.slug], { replaceUrl: true });
          }
        },
        error: err => {
          this.isLoading.set(false);
          console.error(err);
        }
      });
    });
  }

  addItem() {
    if (this.isAddButtonDisabled()) return;

    const product = this.product();

    if (!product) return;

    if (!product.isActive) {
      this.toastService.error(
        'Proizvod nije dostupan',
        'Ovaj proizvod trenutno nije moguće dodati u korpu.'
      );
      return;
    }

    const added = this.cartService.addItem({
      id: product.id,
      type: 'product',
      name: product.name,
      price: this.productPrice(product),
      stockQuantity: product.stockQuantity,
      imageUrl: product.imageUrl
    });

    if (added) {
      this.isAddButtonDisabled.set(true);

      setTimeout(() => {
        this.isAddButtonDisabled.set(false);
      }, 3000);

      this.toastService.success('Dodato u korpu', product.name);
      return;
    }

    this.toastService.error(
      'Nema dovoljno na stanju',
      `Dostupno: ${product.stockQuantity} kom.`
    );
  }

  productPrice(product: Product): number {
    if (product.sale <= 0) {
      return product.price;
    }

    return product.price - (product.price / 100 * product.sale);
  }
}
