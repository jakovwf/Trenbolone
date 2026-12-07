import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { ProductList } from './product-list';
import { ProductService } from '../data-access/product.api';
import { Product, PagedResponse } from '../models/product.model';

describe('ProductList', () => {
  let component: ProductList;
  let fixture: ComponentFixture<ProductList>;
  let productServiceMock: {
    getAll: ReturnType<typeof vi.fn>;
  };

  const product: Product = {
    id: 1,
    name: 'Whey',
    slug: 'whey',
    price: 3500,
    stockQuantity: 8,
    imageUrl: '/whey.png',
    isActive: true,
    isNew: true,
    sale: 0,
    categoryName: 'Proteini',
  };

  const pageResponse = (data: Product[]): PagedResponse<Product> => ({
    data,
    page: 1,
    pageSize: 20,
    totalCount: data.length,
    totalPages: 1,
    hasNextPage: false,
    hasPreviousPage: false,
  });

  beforeEach(async () => {
    productServiceMock = {
      getAll: vi.fn().mockReturnValue(of(pageResponse([product]))),
    };

    await TestBed.configureTestingModule({
      imports: [ProductList],
      providers: [
        provideRouter([]),
        {
          provide: ProductService,
          useValue: productServiceMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ProductList);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();

    expect(component).toBeTruthy();
  });

  it('loads products on initialization through the product service', () => {
    fixture.detectChanges();

    expect(productServiceMock.getAll).toHaveBeenCalledWith(1, 20, {});
    expect(component.products()).toEqual([product]);
    expect(component.isLoading()).toBe(false);
  });

  it('supports an empty product list', () => {
    productServiceMock.getAll.mockReturnValue(of(pageResponse([])));

    fixture.detectChanges();

    expect(component.products()).toEqual([]);
    expect(component.filteredProducts()).toEqual([]);
  });

  it('clears loading state when the product service fails', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    productServiceMock.getAll.mockReturnValue(throwError(() => new Error('network')));

    fixture.detectChanges();

    expect(component.isLoading()).toBe(false);
    expect(consoleError).toHaveBeenCalledWith('Greska pri ucitavanju proizvoda:', expect.any(Error));
    consoleError.mockRestore();
  });

  it('requests another page and scrolls to the top', () => {
    const scrollTo = vi.spyOn(window, 'scrollTo').mockImplementation(() => undefined);
    fixture.detectChanges();
    productServiceMock.getAll.mockClear();

    component.setPage(2);

    expect(productServiceMock.getAll).toHaveBeenCalledWith(2, 20, {});
    expect(scrollTo).toHaveBeenCalledWith({ top: 0, behavior: 'smooth' });
    scrollTo.mockRestore();
  });
});
