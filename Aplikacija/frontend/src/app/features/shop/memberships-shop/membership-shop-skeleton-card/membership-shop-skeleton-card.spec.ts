import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MembershipShopSkeletonCard } from './membership-shop-skeleton-card';

describe('MembershipShopSkeletonCard', () => {
  let component: MembershipShopSkeletonCard;
  let fixture: ComponentFixture<MembershipShopSkeletonCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MembershipShopSkeletonCard],
    }).compileComponents();

    fixture = TestBed.createComponent(MembershipShopSkeletonCard);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
