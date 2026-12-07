import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { ProductCard } from './product-card/product-card';
import { Product, ProductFilters } from '../models/product.model';
import { ProductService } from '../data-access/product.api';
import { ProductSkeletonCard } from './product-skeleton-card/product-skeleton-card';
import { finalize } from 'rxjs';


@Component({
  selector: 'app-product-list',
  imports: [ProductCard, ProductSkeletonCard],
  templateUrl: './product-list.html',
  styleUrl: './product-list.css',
})


export class ProductList {
  
  private readonly productService = inject(ProductService);
  private currentRequestId = 0;

  filters = input<ProductFilters>({});
  products = signal<Product[]>([]);

  page = signal(1);
  pageSize = signal(20);
  totalPages = signal(1);
  hasNextPage = signal(false);
  hasPreviousPage = signal(false);

  isLoading = signal(false);
  skeletonItems = Array.from({ length: 20 });

  constructor() {
    effect(() => {
      this.loadProducts(1, this.filters());
    });
  }

  loadProducts(page = 1, filters = this.filters()) {
    const requestId = ++this.currentRequestId;

    this.isLoading.set(true);
    this.productService.getAll(page, this.pageSize(), filters)
      .pipe(finalize(() => {
        if (requestId === this.currentRequestId) {
          this.isLoading.set(false);
        }
      }))
      .subscribe({
        next: response => {
          if (requestId !== this.currentRequestId) {
            return;
          }

          this.products.set(response.data);
          this.page.set(response.page);
          this.totalPages.set(response.totalPages);
          this.hasNextPage.set(response.hasNextPage);
          this.hasPreviousPage.set(response.hasPreviousPage);
        },
        error: error => {
          if (requestId === this.currentRequestId) {
            console.error('Greska pri ucitavanju proizvoda:', error);
          }
        },
      });
  }

  setPage(pageNumber : number){
    if (pageNumber > 0 && pageNumber < this.pageSize() ) {
      this.loadProducts(pageNumber);
      window.scrollTo({
        top: 0,
        behavior: 'smooth'
      });
    }
  }


  filteredProducts = computed(() => this.products());
}
