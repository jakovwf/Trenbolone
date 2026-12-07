import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { StatsPage } from './stats-page';
import { BusinessOverviewStats, GymAccessLog } from '../data-access/gym-stats.api';

describe('StatsPage', () => {
  let component: StatsPage;
  let fixture: ComponentFixture<StatsPage>;
  let statsServiceMock: {
    getCurrentUsers: ReturnType<typeof vi.fn>;
    getVisitStats: ReturnType<typeof vi.fn>;
    getRevenueStats: ReturnType<typeof vi.fn>;
    getBusinessOverview: ReturnType<typeof vi.fn>;
  };

  const business: BusinessOverviewStats = {
    topProducts: [{ productId: 1, name: 'Whey', quantitySold: 3, revenue: 9000 }],
    topMemberships: [{ membershipId: 2, name: 'Mesecna', quantitySold: 2, revenue: 6000 }],
    revenueBreakdown: {
      productRevenue: 9000,
      membershipRevenue: 6000,
      productRevenuePercent: 60,
      membershipRevenuePercent: 40,
    },
    membershipRenewals: {
      renewedThisMonth: 5,
      notRenewedThisMonth: 1,
    },
    membershipDistribution: [{ membershipId: 2, name: 'Mesecna', activeUsers: 12, percent: 75 }],
  };

  beforeEach(async () => {
    statsServiceMock = {
      getCurrentUsers: vi.fn().mockReturnValue(of({ currentUsers: 4 })),
      getVisitStats: vi.fn().mockReturnValue(of([{ label: 'Pon', value: 6 }])),
      getRevenueStats: vi.fn().mockReturnValue(of([{ label: 'Pon', value: 15000 }])),
      getBusinessOverview: vi.fn().mockReturnValue(of(business)),
    };

    TestBed.overrideComponent(StatsPage, {
      set: {
        imports: [],
        template: '',
      },
    });

    await TestBed.configureTestingModule({
      imports: [StatsPage],
      providers: [
        {
          provide: GymAccessLog,
          useValue: statsServiceMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(StatsPage);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();

    expect(component).toBeTruthy();
  });

  it('loads current users and chart data on initialization', () => {
    fixture.detectChanges();

    expect(statsServiceMock.getCurrentUsers).toHaveBeenCalled();
    expect(statsServiceMock.getVisitStats).toHaveBeenCalledWith('month');
    expect(statsServiceMock.getRevenueStats).toHaveBeenCalledWith('month');
    expect(component.currentUsers).toBe(4);
    expect(component.totalVisits).toBe(6);
    expect(component.totalRevenue).toBe(15000);
    expect(component.visitsChartData.labels).toEqual(['Pon']);
    expect(component.isLoading).toBe(false);
  });

  it('falls back to empty stats when the service fails', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    statsServiceMock.getCurrentUsers.mockReturnValue(throwError(() => new Error('users')));
    statsServiceMock.getVisitStats.mockReturnValue(throwError(() => new Error('visits')));
    statsServiceMock.getRevenueStats.mockReturnValue(throwError(() => new Error('revenue')));
    statsServiceMock.getBusinessOverview.mockReturnValue(throwError(() => new Error('business')));

    fixture.detectChanges();

    expect(component.currentUsers).toBe(0);
    expect(component.totalVisits).toBe(0);
    expect(component.totalRevenue).toBe(0);
    expect(component.businessOverview.topProducts).toEqual([]);
    expect(component.isLoading).toBe(false);
    expect(consoleError).toHaveBeenCalled();
    consoleError.mockRestore();
  });

  it('reloads data when the period changes', () => {
    fixture.detectChanges();
    statsServiceMock.getVisitStats.mockClear();
    statsServiceMock.getRevenueStats.mockClear();

    component.changePeriod('week');

    expect(component.selectedPeriod).toBe('week');
    expect(statsServiceMock.getVisitStats).toHaveBeenCalledWith('week');
    expect(statsServiceMock.getRevenueStats).toHaveBeenCalledWith('week');
  });
});
