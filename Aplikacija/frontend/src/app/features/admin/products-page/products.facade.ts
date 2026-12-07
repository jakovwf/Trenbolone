import { ChangeDetectorRef, DOCUMENT, Inject, Injectable, OnInit, signal } from '@angular/core';
import { finalize } from 'rxjs';
import {
  AdminProductService,
  CategoryFormValue,
  ProductCategory,
  ProductFormValue,
} from '../data-access/admin-product.api';
import { Product } from '../../shop/models/product.model';
import { ConfirmationDialogService } from '../../../shared/services/confirmation-dialog.service';

@Injectable()
export class ProductsAdminFacade implements OnInit {
  products: Product[] = [];
  categories: ProductCategory[] = [];
  totalProductsCount = 0;
  activeProductsCount = 0;
  lowStockCount = 0;
  page = 1;
  readonly pageSize = 20;
  totalPages = 1;
  searchTerm = '';
  activeTab: 'products' | 'categories' = 'products';

  selectedProduct: Product | null = null;
  selectedCategory: ProductCategory | null = null;

  isLoading = false;

  isSavingProduct = signal(false);
  deletingProductId = signal<number | null>(null);
  togglingProductId = signal<number | null>(null);

  isSavingCategory = signal(false);
  deletingCategoryId = signal<number | null>(null);

  errorMessage: string | null = null;
  successMessage: string | null = null;
  imagePreviewUrl: string | null = null;

  productForm: ProductFormValue = this.emptyProductForm();
  categoryForm: CategoryFormValue = this.emptyCategoryForm();

  constructor(
    private adminProductService: AdminProductService,
    private cdr: ChangeDetectorRef,
    @Inject(DOCUMENT) private document: Document,
    private confirmation: ConfirmationDialogService
  ) {}

  ngOnInit(): void {
    this.loadData();
  }

  get pageNumbers(): Array<number | 'ellipsis'> {
    if (this.totalPages <= 7) {
      return Array.from({ length: this.totalPages }, (_, index) => index + 1);
    }

    const visible = [...new Set([1, this.page - 1, this.page, this.page + 1, this.totalPages])]
      .filter(page => page >= 1 && page <= this.totalPages)
      .sort((a, b) => a - b);
    const pages: Array<number | 'ellipsis'> = [];

    visible.forEach((page, index) => {
      if (index > 0 && page - visible[index - 1] > 1) pages.push('ellipsis');
      pages.push(page);
    });

    return pages;
  }

  loadData(clearMessages = true): void {
    this.isLoading = true;

    if (clearMessages) {
      this.errorMessage = null;
      this.successMessage = null;
    }

    this.cdr.detectChanges();

    this.adminProductService.getCategories().subscribe({
      next: categories => {
        this.categories = categories.filter(category => !category.isDeleted);
        this.loadProducts();
      },
      error: err => {
        console.error('Categories load error:', err);
        this.errorMessage = 'Greška pri učitavanju kategorija.';
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  loadProducts(): void {
    this.adminProductService.getProducts(this.page, this.pageSize, this.searchTerm).subscribe({
      next: response => {
        this.products = response.data;
        this.page = response.page;
        this.totalPages = Math.max(response.totalPages, 1);
        this.totalProductsCount = response.totalCount;
        this.activeProductsCount = response.activeCount ?? this.products.filter(product => product.isActive).length;
        this.lowStockCount = response.lowStockCount ?? this.products.filter(product => product.stockQuantity <= 5).length;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Products load error:', err);
        this.errorMessage = 'Greška pri učitavanju proizvoda.';
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  searchProducts(): void {
    this.page = 1;
    this.isLoading = true;
    this.loadProducts();
  }

  setPage(page: number): void {
    if (page === this.page || page < 1 || page > this.totalPages || this.isLoading) return;

    this.page = page;
    this.isLoading = true;
    this.loadProducts();
    setTimeout(() => this.document.getElementById('products-list-card')?.scrollIntoView({
      behavior: 'smooth',
      block: 'start',
    }));
  }

  selectProduct(product: Product): void {
    this.selectedProduct = product;
    const category = this.categories.find(item => item.name === product.categoryName);

    this.productForm = {
      name: product.name,
      slug: product.slug,
      description: product.description ?? '',
      price: product.price,
      stockQuantity: product.stockQuantity,
      imageUrl: product.imageUrl,
      imageFile: null,
      isActive: product.isActive,
      productCategoryId: category?.id ?? null,
      isNew: product.isNew,
    };

    this.imagePreviewUrl = product.imageUrl || null;
    this.scrollToCard('product-form-card');
  }

  newProduct(): void {
    this.selectedProduct = null;
    this.productForm = this.emptyProductForm();
    this.imagePreviewUrl = null;
  }

  onImageSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;

    this.productForm.imageFile = file;

    if (!file) {
      this.imagePreviewUrl = this.productForm.imageUrl || null;
      return;
    }

    this.imagePreviewUrl = URL.createObjectURL(file);
  }

  saveProduct(): void {
    if (this.isSavingProduct()) {
      return;
    }

    this.errorMessage = null;
    this.successMessage = null;
    this.isSavingProduct.set(true);
    this.cdr.detectChanges();

    const wasEditing = this.selectedProduct !== null;
    const request = this.selectedProduct
      ? this.adminProductService.updateProduct(this.selectedProduct.id, this.productForm)
      : this.adminProductService.createProduct(this.productForm);

    request
      .pipe(
        finalize(() => {
          this.isSavingProduct.set(false);
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: product => {
          this.successMessage = this.selectedProduct
            ? `Proizvod ${product.name} je ažuriran.`
            : `Proizvod ${product.name} je dodat.`;

          this.newProduct();
          this.loadProducts();
          if (wasEditing) this.scrollToPageTop();
        },
        error: err => {
          console.error('Product save error:', err);
          this.errorMessage = 'Greška pri čuvanju proizvoda.';
          this.cdr.detectChanges();
        },
      });
  }

  toggleProduct(product: Product): void {
    if (this.togglingProductId() !== null) {
      return;
    }

    this.errorMessage = null;
    this.successMessage = null;
    this.togglingProductId.set(product.id);
    this.cdr.detectChanges();

    this.adminProductService
      .toggleProductActive(product.id)
      .pipe(
        finalize(() => {
          this.togglingProductId.set(null);
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: () => {
          this.successMessage = `Proizvod ${product.name} je ${product.isActive ? 'deaktiviran' : 'aktiviran'}.`;
          this.loadProducts();
          this.scrollToPageTop();
        },
        error: err => {
          console.error('Product toggle error:', err);
          this.errorMessage = 'Greška pri promeni statusa proizvoda.';
          this.cdr.detectChanges();
        },
      });
  }

  requestToggleProduct(product: Product): void {
    if (!product.isActive) {
      this.toggleProduct(product);
      return;
    }

    this.confirmation.open({
      title: 'Deaktivacija proizvoda',
      message: `Da li ste sigurni da želite da deaktivirate proizvod „${product.name}“?`,
      onConfirm: () => this.toggleProduct(product),
    });
  }

  deleteProduct(product: Product): void {
    if (this.deletingProductId() !== null) {
      return;
    }

    this.errorMessage = null;
    this.successMessage = null;
    this.deletingProductId.set(product.id);
    this.cdr.detectChanges();

    this.adminProductService
      .deleteProduct(product.id)
      .pipe(
        finalize(() => {
          this.deletingProductId.set(null);
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: () => {
          this.successMessage = `Proizvod ${product.name} je obrisan.`;

          if (this.selectedProduct?.id === product.id) {
            this.newProduct();
          }

          this.loadProducts();
          this.scrollToPageTop();
        },
        error: err => {
          console.error('Product delete error:', err);
          this.errorMessage = 'Greška pri brisanju proizvoda.';
          this.cdr.detectChanges();
        },
      });
  }

  requestDeleteProduct(product: Product): void {
    this.confirmation.open({
      title: 'Brisanje proizvoda',
      message: `Da li ste sigurni da želite da obrišete proizvod „${product.name}“?`,
      onConfirm: () => this.deleteProduct(product),
    });
  }

  selectCategory(category: ProductCategory): void {
    this.selectedCategory = category;
    this.categoryForm = {
      name: category.name,
      slug: category.slug,
    };
    this.scrollToCard('category-form-card');
  }

  private scrollToCard(id: string): void {
    setTimeout(() => this.document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'nearest' }));
  }

  private scrollToPageTop(): void {
    setTimeout(() => this.document.getElementById('products-page-top')?.scrollIntoView({
      behavior: 'smooth',
      block: 'start',
    }));
  }

  newCategory(): void {
    this.selectedCategory = null;
    this.categoryForm = this.emptyCategoryForm();
  }

  saveCategory(): void {
    if (this.isSavingCategory()) {
      return;
    }

    this.errorMessage = null;
    this.successMessage = null;
    this.isSavingCategory.set(true);
    this.cdr.detectChanges();

    const request = this.selectedCategory
      ? this.adminProductService.updateCategory(this.selectedCategory.id, this.categoryForm)
      : this.adminProductService.createCategory(this.categoryForm);

    request
      .pipe(
        finalize(() => {
          this.isSavingCategory.set(false);
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: category => {
          this.successMessage = this.selectedCategory
            ? `Kategorija ${category.name} je ažurirana.`
            : `Kategorija ${category.name} je dodata.`;

          this.selectedCategory = category;
          this.loadData(false);
        },
        error: err => {
          console.error('Category save error:', err);
          this.errorMessage = 'Greška pri čuvanju kategorije.';
          this.cdr.detectChanges();
        },
      });
  }

  deleteCategory(category: ProductCategory): void {
    if (this.deletingCategoryId() !== null) {
      return;
    }

    this.errorMessage = null;
    this.successMessage = null;
    this.deletingCategoryId.set(category.id);
    this.cdr.detectChanges();

    this.adminProductService
      .deleteCategory(category.id)
      .pipe(
        finalize(() => {
          this.deletingCategoryId.set(null);
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: () => {
          this.successMessage = `Kategorija ${category.name} je obrisana.`;

          if (this.selectedCategory?.id === category.id) {
            this.newCategory();
          }

          this.loadData(false);
        },
        error: err => {
          console.error('Category delete error:', err);
          this.errorMessage = 'Greška pri brisanju kategorije.';
          this.cdr.detectChanges();
        },
      });
  }

  requestDeleteCategory(category: ProductCategory): void {
    this.confirmation.open({
      title: 'Brisanje kategorije',
      message: `Da li ste sigurni da želite da obrišete kategoriju „${category.name}“?`,
      onConfirm: () => this.deleteCategory(category),
    });
  }

  formatMoney(value: number): string {
    return new Intl.NumberFormat('sr-Latn-RS', {
      style: 'currency',
      currency: 'RSD',
      maximumFractionDigits: 0,
    }).format(value);
  }

  private emptyProductForm(): ProductFormValue {
    return {
      name: '',
      slug: '',
      description: '',
      price: 0,
      stockQuantity: 0,
      imageUrl: '',
      imageFile: null,
      isActive: true,
      productCategoryId: null,
      isNew: false,
    };
  }

  private emptyCategoryForm(): CategoryFormValue {
    return {
      name: '',
      slug: '',
    };
  }
}
