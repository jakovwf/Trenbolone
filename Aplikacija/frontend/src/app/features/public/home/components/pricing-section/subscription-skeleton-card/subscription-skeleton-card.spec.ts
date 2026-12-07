import { ComponentFixture, TestBed } from '@angular/core/testing';

import { SubscriptionSkeletonCard } from './subscription-skeleton-card';

describe('SubscriptionSkeletonCard', () => {
  let component: SubscriptionSkeletonCard;
  let fixture: ComponentFixture<SubscriptionSkeletonCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SubscriptionSkeletonCard],
    }).compileComponents();

    fixture = TestBed.createComponent(SubscriptionSkeletonCard);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
