import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ProductSkeletonCard } from './product-skeleton-card';

describe('ProductSkeletonCard', () => {
  let component: ProductSkeletonCard;
  let fixture: ComponentFixture<ProductSkeletonCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProductSkeletonCard],
    }).compileComponents();

    fixture = TestBed.createComponent(ProductSkeletonCard);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
