import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResponse, Product } from '../../shop/models/product.model';
import { environment } from '../../../../environments/environment';

export interface ProductCategory {
  id: number;
  name: string;
  slug: string;
  isDeleted: boolean;
}

export interface ProductFormValue {
  name: string;
  slug: string;
  description: string;
  price: number;
  stockQuantity: number;
  imageUrl: string;
  imageFile?: File | null;
  isActive: boolean;
  productCategoryId?: number | null;
  isNew: boolean;
}

export interface CategoryFormValue {
  name: string;
  slug: string;
}

@Injectable({ providedIn: 'root' })
export class AdminProductService {
  private readonly productBase = `${environment.apiUrl}/Product`;
  private readonly categoryBase = `${environment.apiUrl}/ProductCategory`;

  constructor(private http: HttpClient) {}

  getProducts(page = 1, pageSize = 100, searchTerm = ''): Observable<PagedResponse<Product>> {
    const params = new HttpParams()
      .set('page', page)
      .set('pageSize', pageSize)
      .set('searchTerm', searchTerm);

    return this.http.get<PagedResponse<Product>>(this.productBase, { params });
  }

  createProduct(value: ProductFormValue): Observable<Product> {
    return this.http.post<Product>(this.productBase, this.toFormData(value));
  }

  updateProduct(id: number, value: ProductFormValue): Observable<Product> {
    return this.http.put<Product>(`${this.productBase}/${id}`, this.toFormData(value));
  }

  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(`${this.productBase}/${id}`);
  }

  toggleProductActive(id: number): Observable<void> {
    return this.http.patch<void>(`${this.productBase}/${id}/toggle-active`, {});
  }

  getCategories(): Observable<ProductCategory[]> {
    return this.http.get<ProductCategory[]>(this.categoryBase);
  }

  createCategory(value: CategoryFormValue): Observable<ProductCategory> {
    return this.http.post<ProductCategory>(this.categoryBase, value);
  }

  updateCategory(id: number, value: CategoryFormValue): Observable<ProductCategory> {
    return this.http.put<ProductCategory>(`${this.categoryBase}/${id}`, value);
  }

  deleteCategory(id: number): Observable<void> {
    return this.http.delete<void>(`${this.categoryBase}/${id}`);
  }

  private toFormData(value: ProductFormValue): FormData {
    const formData = new FormData();

    formData.set('name', value.name);
    formData.set('slug', value.slug);
    formData.set('description', value.description);
    formData.set('price', String(value.price));
    formData.set('stockQuantity', String(value.stockQuantity));
    formData.set('imageUrl', value.imageUrl);
    formData.set('isActive', String(value.isActive));
    formData.set('isNew', String(value.isNew));

    if (value.imageFile) {
      formData.set('image', value.imageFile);
    }

    if (value.productCategoryId) {
      formData.set('productCategoryId', String(value.productCategoryId));
    }

    return formData;
  }
}
