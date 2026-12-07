import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { AdminProductService, ProductFormValue } from './admin-product.api';
import { environment } from '../../../../environments/environment';
import { Product } from '../../shop/models/product.model';

describe('AdminProductService', () => {
  let service: AdminProductService;
  let http: HttpTestingController;

  const product: Product = {
    id: 1,
    name: 'Whey',
    slug: 'whey',
    price: 4999,
    stockQuantity: 12,
    imageUrl: 'whey.png',
    isActive: true,
    isNew: false,
    sale: 0,
  };

  const formValue: ProductFormValue = {
    name: 'Whey',
    slug: 'whey',
    description: 'Protein powder',
    price: 4999,
    stockQuantity: 12,
    imageUrl: 'whey.png',
    imageFile: new File(['image'], 'whey.png', { type: 'image/png' }),
    isActive: true,
    productCategoryId: 2,
    isNew: false,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [AdminProductService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(AdminProductService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('gets products with paging and search params', () => {
    const response = {
      data: [product],
      page: 1,
      pageSize: 20,
      totalCount: 1,
      totalPages: 1,
      hasNextPage: false,
      hasPreviousPage: false,
    };

    service.getProducts(1, 20, 'whey').subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(request => request.url === `${environment.apiUrl}/Product`);
    expect(req.request.method).toBe('GET');
    expect(req.request.params.get('page')).toBe('1');
    expect(req.request.params.get('pageSize')).toBe('20');
    expect(req.request.params.get('searchTerm')).toBe('whey');
    req.flush(response);
  });

  it('creates product as FormData with image and category id', () => {
    service.createProduct(formValue).subscribe(result => expect(result).toEqual(product));

    const req = http.expectOne(`${environment.apiUrl}/Product`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);
    const formData = req.request.body;
    expect(formData.get('name')).toBe('Whey');
    expect(formData.get('price')).toBe('4999');
    expect(formData.get('stockQuantity')).toBe('12');
    expect(formData.get('isActive')).toBe('true');
    expect(formData.get('productCategoryId')).toBe('2');
    expect(formData.get('image')).toBe(formValue.imageFile);
    req.flush(product);
  });

  it('updates, toggles and deletes product using consistent endpoint format', () => {
    service.updateProduct(1, formValue).subscribe(result => expect(result).toEqual(product));
    const updateReq = http.expectOne(`${environment.apiUrl}/Product/1`);
    expect(updateReq.request.method).toBe('PUT');
    expect(updateReq.request.body instanceof FormData).toBe(true);
    updateReq.flush(product);

    service.toggleProductActive(1).subscribe(result => expect(result).toBeNull());
    const toggleReq = http.expectOne(`${environment.apiUrl}/Product/1/toggle-active`);
    expect(toggleReq.request.method).toBe('PATCH');
    expect(toggleReq.request.body).toEqual({});
    toggleReq.flush(null);

    service.deleteProduct(1).subscribe(result => expect(result).toBeNull());
    const deleteReq = http.expectOne(`${environment.apiUrl}/Product/1`);
    expect(deleteReq.request.method).toBe('DELETE');
    deleteReq.flush(null);
  });
});

