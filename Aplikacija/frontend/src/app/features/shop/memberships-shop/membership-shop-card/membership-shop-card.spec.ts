import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MembershipShopCard } from './membership-shop-card';

describe('MembershipShopCard', () => {
  let component: MembershipShopCard;
  let fixture: ComponentFixture<MembershipShopCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MembershipShopCard],
    }).compileComponents();

    fixture = TestBed.createComponent(MembershipShopCard);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
