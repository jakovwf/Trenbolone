import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { ProductService } from './product.api';
import { environment } from '../../../../environments/environment';
import { PagedResponse, Product, ProductCategory } from '../models/product.model';

describe('ProductService', () => {
  let service: ProductService;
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

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [ProductService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(ProductService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('gets products with paging and filter query params', () => {
    const response: PagedResponse<Product> = {
      data: [product],
      page: 2,
      pageSize: 10,
      totalCount: 1,
      totalPages: 1,
      hasNextPage: false,
      hasPreviousPage: true,
    };

    service.getAll(2, 10, {
      searchTerm: 'whey',
      categoryId: 3,
      minPrice: 1000,
      maxPrice: 6000,
      onSale: true,
      isNew: true,
      sortBy: 'price',
      sortDirection: 'desc',
    }).subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(request => request.url === `${environment.apiUrl}/Product`);
    expect(req.request.method).toBe('GET');
    expect(req.request.params.get('page')).toBe('2');
    expect(req.request.params.get('pageSize')).toBe('10');
    expect(req.request.params.get('searchTerm')).toBe('whey');
    expect(req.request.params.get('categoryId')).toBe('3');
    expect(req.request.params.get('minPrice')).toBe('1000');
    expect(req.request.params.get('maxPrice')).toBe('6000');
    expect(req.request.params.get('onSale')).toBe('true');
    expect(req.request.params.get('isNew')).toBe('true');
    expect(req.request.params.get('sortBy')).toBe('price');
    expect(req.request.params.get('sortDirection')).toBe('desc');
    req.flush(response);
  });

  it('gets product by slug without malformed slashes', () => {
    service.getBySlug('whey').subscribe(result => expect(result).toEqual(product));

    const req = http.expectOne(`${environment.apiUrl}/Product/whey`);
    expect(req.request.method).toBe('GET');
    req.flush(product);
  });

  it('gets product categories from ProductCategory endpoint', () => {
    const categories: ProductCategory[] = [{ id: 1, name: 'Supplements', slug: 'supplements', isDeleted: false }];

    service.getCategories().subscribe(result => expect(result).toEqual(categories));

    const req = http.expectOne(`${environment.apiUrl}/ProductCategory`);
    expect(req.request.method).toBe('GET');
    req.flush(categories);
  });
});

