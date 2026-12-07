import { Component, inject, signal } from '@angular/core';
import { ProductList } from "./product-list/product-list";
import { ProductSearch } from "./product-search/product-search";
import { MembershipsShop } from './memberships-shop/memberships-shop';
import { ProductFilters } from './models/product.model';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';

@Component({
  selector: 'app-shop',
  imports: [ProductList, ProductSearch, MembershipsShop, RouterLink],
  templateUrl: './shop.html',
  styleUrl: './shop.css',
})
export class Shop {
  private readonly router = inject(Router);

  productFilters = signal<ProductFilters>({});

  currentlySelected = signal<'Membership' | 'Product'>('Product');

  constructor() {
    this.syncSelectedTypeWithRoute();

    this.router.events
      .pipe(
        filter(event => event instanceof NavigationEnd),
        takeUntilDestroyed()
      )
      .subscribe(() => this.syncSelectedTypeWithRoute());
  }

  switchShop(type : 'Membership' | 'Product'){
      this.currentlySelected.set(type);
  }

  private syncSelectedTypeWithRoute() {
    const currentPath = this.router.url.split('?')[0].split('#')[0];
    this.currentlySelected.set(
      currentPath === '/shop/memberships' ? 'Membership' : 'Product'
    );
  }
}
