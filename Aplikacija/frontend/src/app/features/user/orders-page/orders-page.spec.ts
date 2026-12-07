import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClient } from '@angular/common/http';
import { of, throwError } from 'rxjs';

import { OrdersPage } from './orders-page';

describe('OrdersPage', () => {
  let component: OrdersPage;
  let fixture: ComponentFixture<OrdersPage>;
  let httpClientMock: {
    get: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    httpClientMock = {
      get: vi.fn().mockReturnValue(of({
        items: [{ id: 1, totalAmount: 1200 }],
        page: 1,
        pageSize: 10,
        totalCount: 1,
        totalPages: 1,
      })),
    };

    await TestBed.configureTestingModule({
      imports: [OrdersPage],
      providers: [
        {
          provide: HttpClient,
          useValue: httpClientMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(OrdersPage);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();

    expect(component).toBeTruthy();
  });

  it('loads user orders without making a real HTTP request', () => {
    fixture.detectChanges();

    expect(httpClientMock.get).toHaveBeenCalledWith(
      expect.stringContaining('/User/my-orders'),
      { params: { page: 1, pageSize: 10 } }
    );
    expect(component.orders()).toEqual([{ id: 1, totalAmount: 1200 }]);
    expect(component.isLoading()).toBe(false);
  });

  it('loads the selected orders page', () => {
    httpClientMock.get.mockReturnValue(of({
      items: [{ id: 2, totalAmount: 2400 }],
      page: 1,
      pageSize: 10,
      totalCount: 21,
      totalPages: 3,
    }));
    fixture.detectChanges();
    httpClientMock.get.mockClear();
    httpClientMock.get.mockReturnValue(of({
      items: [{ id: 3, totalAmount: 3600 }],
      page: 2,
      pageSize: 10,
      totalCount: 21,
      totalPages: 3,
    }));

    component.setPage(2);

    expect(httpClientMock.get).toHaveBeenCalledWith(
      expect.stringContaining('/User/my-orders'),
      { params: { page: 2, pageSize: 10 } }
    );
    expect(component.page()).toBe(2);
    expect(component.orders()).toEqual([{ id: 3, totalAmount: 3600 }]);
  });

  it('handles an empty orders page', () => {
    httpClientMock.get.mockReturnValue(of({
      items: [],
      page: 1,
      pageSize: 10,
      totalCount: 0,
      totalPages: 0,
    }));

    fixture.detectChanges();

    expect(component.orders()).toEqual([]);
    expect(component.totalPages()).toBe(1);
  });

  it('clears loading state when orders fail to load', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    httpClientMock.get.mockReturnValue(throwError(() => new Error('fail')));

    fixture.detectChanges();

    expect(component.orders()).toEqual([]);
    expect(component.isLoading()).toBe(false);
    expect(consoleError).toHaveBeenCalled();
    consoleError.mockRestore();
  });
});
