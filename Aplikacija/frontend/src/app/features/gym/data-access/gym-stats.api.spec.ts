import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { GymAccessLog, GymDailyStatsResponseDto } from './gym-stats.api';
import { environment } from '../../../../environments/environment';

describe('GymAccessLog', () => {
  let service: GymAccessLog;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [GymAccessLog, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(GymAccessLog);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('gets live gym count', () => {
    const response = { currentUsersInGym: 4, lastUpdated: '2026-01-01T10:00:00' };

    service.getLiveCount().subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(`${environment.apiUrl}/GymAccessLog/live`);
    expect(req.request.method).toBe('GET');
    req.flush(response);
  });

  it('gets hourly stats using local midnight ISO without Z suffix', () => {
    service.getHourlyStats(new Date(2026, 0, 2, 15, 30, 45)).subscribe(result => expect(result).toEqual([1, 2]));

    const req = http.expectOne(request => request.url === `${environment.apiUrl}/GymAccessLog/stats/hourly`);
    expect(req.request.method).toBe('GET');
    expect(req.request.params.get('date')).toBe('2026-01-02T00:00:00');
    req.flush([1, 2]);
  });

  it('gets daily stats with start date and days params', () => {
    const response: GymDailyStatsResponseDto = {
      startDate: '2026-01-02T03:04:05',
      days: 7,
      dailyVisits: [1, 2, 3],
    };

    service.getDailyStats(new Date(2026, 0, 2, 3, 4, 5), 7)
      .subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(request => request.url === `${environment.apiUrl}/GymAccessLog/stats`);
    expect(req.request.method).toBe('GET');
    expect(req.request.params.get('startDate')).toBe('2026-01-02T03:04:05');
    expect(req.request.params.get('days')).toBe('7');
    req.flush(response);
  });

  it('gets business overview from AdminStats with period and limit', () => {
    const response = {
      topProducts: [],
      topMemberships: [],
      revenueBreakdown: {
        productRevenue: 0,
        membershipRevenue: 0,
        productRevenuePercent: 0,
        membershipRevenuePercent: 0,
      },
      membershipRenewals: {
        renewedThisMonth: 0,
        notRenewedThisMonth: 0,
      },
      membershipDistribution: [],
    };

    service.getBusinessOverview('month', 3).subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(request => request.url === `${environment.apiUrl}/AdminStats/business-overview`);
    expect(req.request.method).toBe('GET');
    expect(req.request.params.get('period')).toBe('month');
    expect(req.request.params.get('limit')).toBe('3');
    req.flush(response);
  });
});

