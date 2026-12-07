import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { Shop } from './shop';
import { ProductService } from './data-access/product.api';
import { PagedResponse, Product, ProductCategory } from './models/product.model';

describe('Shop', () => {
  let component: Shop;
  let fixture: ComponentFixture<Shop>;
  let productServiceMock: {
    getAll: ReturnType<typeof vi.fn>;
    getCategories: ReturnType<typeof vi.fn>;
  };

  const product: Product = {
    id: 1,
    name: 'Whey protein',
    slug: 'whey-protein',
    price: 3500,
    stockQuantity: 12,
    imageUrl: '/whey.png',
    isActive: true,
    categoryName: 'Proteini',
    isNew: true,
    sale: 0,
  };

  const category: ProductCategory = {
    id: 10,
    name: 'Proteini',
    slug: 'proteini',
    isDeleted: false,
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

  function createComponent(): void {
    fixture = TestBed.createComponent(Shop);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(async () => {
    productServiceMock = {
      getAll: vi.fn().mockReturnValue(of(pageResponse([product]))),
      getCategories: vi.fn().mockReturnValue(of([category])),
    };

    await TestBed.configureTestingModule({
      imports: [Shop],
      providers: [
        provideRouter([]),
        {
          provide: ProductService,
          useValue: productServiceMock,
        },
      ],
    }).compileComponents();
  });

  it('should create', () => {
    createComponent();

    expect(component).toBeTruthy();
  });

  it('loads products and categories on initialization through mocked ProductService', () => {
    createComponent();

    expect(productServiceMock.getAll).toHaveBeenCalledWith(1, 20, {});
    expect(productServiceMock.getCategories).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Whey protein');
    expect(fixture.nativeElement.textContent).toContain('Proteini');
  });

  it('renders an empty product list without making a real HTTP request', () => {
    productServiceMock.getAll.mockReturnValue(of(pageResponse([])));
    productServiceMock.getCategories.mockReturnValue(of([]));

    createComponent();

    expect(productServiceMock.getAll).toHaveBeenCalled();
    expect(productServiceMock.getCategories).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).not.toContain('Whey protein');
  });

  it('handles product loading errors without leaking a backend request', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const error = new Error('products failed');
    productServiceMock.getAll.mockReturnValue(throwError(() => error));

    createComponent();

    expect(productServiceMock.getAll).toHaveBeenCalled();
    expect(consoleError).toHaveBeenCalledWith('Greska pri ucitavanju proizvoda:', error);
    expect(component.currentlySelected()).toBe('Product');
    consoleError.mockRestore();
  });

  it('handles category loading errors without leaking a backend request', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const error = new Error('categories failed');
    productServiceMock.getCategories.mockReturnValue(throwError(() => error));

    createComponent();

    expect(productServiceMock.getCategories).toHaveBeenCalled();
    expect(consoleError).toHaveBeenCalledWith('Greska pri ucitavanju kategorija:', error);
    expect(component.currentlySelected()).toBe('Product');
    consoleError.mockRestore();
  });

  it('switches to the memberships view without triggering additional product API calls', () => {
    createComponent();
    productServiceMock.getAll.mockClear();
    productServiceMock.getCategories.mockClear();

    component.switchShop('Membership');
    fixture.detectChanges();

    expect(component.currentlySelected()).toBe('Membership');
    expect(productServiceMock.getAll).not.toHaveBeenCalled();
    expect(productServiceMock.getCategories).not.toHaveBeenCalled();
  });
});
