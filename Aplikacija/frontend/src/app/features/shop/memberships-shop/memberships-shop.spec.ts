import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MembershipsShop } from './memberships-shop';
import { provideRouter } from '@angular/router';

describe('MembershipsShop', () => {
  let component: MembershipsShop;
  let fixture: ComponentFixture<MembershipsShop>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MembershipsShop],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(MembershipsShop);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
