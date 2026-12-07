import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { ProductSearch } from './product-search';
import { ProductService } from '../data-access/product.api';
import { ProductCategory, ProductFilters } from '../models/product.model';

describe('ProductSearch', () => {
  let component: ProductSearch;
  let fixture: ComponentFixture<ProductSearch>;
  let productServiceMock: {
    getCategories: ReturnType<typeof vi.fn>;
  };

  const category: ProductCategory = {
    id: 10,
    name: 'Proteini',
    slug: 'proteini',
    isDeleted: false,
  };

  function createComponent(): void {
    fixture = TestBed.createComponent(ProductSearch);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(async () => {
    productServiceMock = {
      getCategories: vi.fn().mockReturnValue(of([category])),
    };

    await TestBed.configureTestingModule({
      imports: [ProductSearch],
      providers: [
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

  it('loads categories through the mocked product service', () => {
    createComponent();

    expect(productServiceMock.getCategories).toHaveBeenCalled();
    expect(component.categories()).toEqual([category]);
    expect(fixture.nativeElement.textContent).toContain('Proteini');
  });

  it('supports an empty categories response', () => {
    productServiceMock.getCategories.mockReturnValue(of([]));

    createComponent();

    expect(component.categories()).toEqual([]);
    expect(fixture.nativeElement.textContent).toContain('Sve kategorije');
  });

  it('handles category loading errors', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const error = new Error('categories failed');
    productServiceMock.getCategories.mockReturnValue(throwError(() => error));

    createComponent();

    expect(component.categories()).toEqual([]);
    expect(consoleError).toHaveBeenCalledWith('Greska pri ucitavanju kategorija:', error);
    consoleError.mockRestore();
  });

  it('emits filter changes for category, price and sale filters', () => {
    createComponent();
    const emitted: ProductFilters[] = [];
    component.filtersChange.subscribe(filters => emitted.push(filters));

    component.onCategory('10');
    component.onMinPrice('1000');
    component.onMaxPrice('5000');
    component.onSale(true);

    expect(emitted).toEqual([
      { categoryId: 10 },
      { categoryId: 10, minPrice: 1000 },
      { categoryId: 10, minPrice: 1000, maxPrice: 5000 },
      { categoryId: 10, minPrice: 1000, maxPrice: 5000, onSale: true },
    ]);
  });

  it('debounces search filter emission', () => {
    vi.useFakeTimers();
    createComponent();
    const emitted: ProductFilters[] = [];
    component.filtersChange.subscribe(filters => emitted.push(filters));

    component.onSearch(' whey ');
    expect(emitted).toEqual([]);

    vi.advanceTimersByTime(300);

    expect(emitted).toEqual([{ searchTerm: 'whey' }]);
    vi.useRealTimers();
  });
});
