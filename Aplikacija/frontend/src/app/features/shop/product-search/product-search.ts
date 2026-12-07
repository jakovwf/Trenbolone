import { Component, inject, output, signal } from '@angular/core';
import { ProductCategory, ProductFilters } from '../models/product.model';
import { ProductService } from '../data-access/product.api';

@Component({
  selector: 'app-product-search',
  imports: [],
  templateUrl: './product-search.html',
  styleUrl: './product-search.css',
})
export class ProductSearch {
  private readonly productService = inject(ProductService);
  private searchDebounceId: ReturnType<typeof setTimeout> | null = null;

  filtersChange = output<ProductFilters>();

  categories = signal<ProductCategory[]>([]);
  filters = signal<ProductFilters>({});
  filtersOpen = signal(false);
  filtersClosing = signal(false);
  private closeFiltersTimeout: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    this.productService.getCategories().subscribe({
      next: categories => this.categories.set(categories),
      error: error => console.error('Greska pri ucitavanju kategorija:', error),
    });
  }

  onSearch(value: string) {
    this.updateFilters({ searchTerm: value.trim() || undefined }, true);
  }

  onCategory(value: string) {
    this.updateFilters({ categoryId: value ? Number(value) : undefined });
  }

  onMinPrice(value: string) {
    this.updateFilters({ minPrice: value ? Number(value) : undefined });
  }

  onMaxPrice(value: string) {
    this.updateFilters({ maxPrice: value ? Number(value) : undefined });
  }

  onSale(checked: boolean) {
    this.updateFilters({ onSale: checked || undefined });
  }

  onNew(checked: boolean) {
    this.updateFilters({ isNew: checked || undefined });
  }

  onSort(value: string) {
    const [sortBy, sortDirection] = value.split('-') as [
      ProductFilters['sortBy'] | '',
      ProductFilters['sortDirection'] | undefined
    ];

    this.updateFilters({
      sortBy: sortBy || undefined,
      sortDirection: sortDirection || undefined,
    });
  }

  toggleFilters() {
    if (this.filtersClosing()) {
      this.clearCloseFiltersTimeout();
      this.filtersClosing.set(false);
      this.filtersOpen.set(true);
      return;
    }

    if (this.filtersOpen()) {
      this.closeFilters();
      return;
    }

    this.clearCloseFiltersTimeout();
    this.filtersOpen.set(true);
    this.filtersClosing.set(false);
  }

  private updateFilters(changes: ProductFilters, debounce = false) {
    this.filters.update(current => ({
      ...current,
      ...changes,
    }));

    if (debounce) {
      if (this.searchDebounceId) {
        clearTimeout(this.searchDebounceId);
      }

      this.searchDebounceId = setTimeout(() => this.emitFilters(), 300);
      return;
    }

    this.emitFilters();
  }

  private emitFilters() {
    this.filtersChange.emit(this.filters());
  }

  private closeFilters() {
    this.filtersClosing.set(true);
    this.clearCloseFiltersTimeout();
    this.closeFiltersTimeout = setTimeout(() => {
      this.filtersOpen.set(false);
      this.filtersClosing.set(false);
    }, 180);
  }

  private clearCloseFiltersTimeout() {
    if (this.closeFiltersTimeout) {
      clearTimeout(this.closeFiltersTimeout);
      this.closeFiltersTimeout = null;
    }
  }
}
