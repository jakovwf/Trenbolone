import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

export interface GymLiveCountResponseDto {
  currentUsersInGym: number;
  lastUpdated: string;
}

export interface GymDailyStatsResponseDto {
  startDate: string;
  days: number;
  dailyVisits: number[];
}

export type StatsPeriod = 'day' | 'week' | 'month' | 'sixMonths' | 'year';

export interface AdminStatsPoint {
  label: string;
  value: number;
}

export interface CurrentUsersResponse {
  currentUsers: number;
}

export interface TopProductStat {
  productId: number;
  name: string;
  quantitySold: number;
  revenue: number;
}

export interface TopMembershipStat {
  membershipId: number;
  name: string;
  quantitySold: number;
  revenue: number;
}

export interface RevenueBreakdownStat {
  productRevenue: number;
  membershipRevenue: number;
  productRevenuePercent: number;
  membershipRevenuePercent: number;
}

export interface MembershipRenewalsStat {
  renewedThisMonth: number;
  notRenewedThisMonth: number;
}

export interface MembershipDistributionStat {
  membershipId: number;
  name: string;
  activeUsers: number;
  percent: number;
}

export interface BusinessOverviewStats {
  topProducts: TopProductStat[];
  topMemberships: TopMembershipStat[];
  revenueBreakdown: RevenueBreakdownStat;
  membershipRenewals: MembershipRenewalsStat;
  membershipDistribution: MembershipDistributionStat[];
}

@Injectable({ providedIn: 'root' })
export class GymAccessLog {
  private readonly base = `${environment.apiUrl}/GymAccessLog`;
  private readonly statsBase = `${environment.apiUrl}/AdminStats`;

  constructor(private http: HttpClient) {}

  private toLocalISO(d: Date): string {
    const pad = (n: number) => n.toString().padStart(2, '0');
    return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
         + `T${pad(d.getHours())}:${pad(d.getMinutes())}:${pad(d.getSeconds())}`;
  }

  getLiveCount(): Observable<GymLiveCountResponseDto> {
    return this.http.get<GymLiveCountResponseDto>(`${this.base}/live`);
  }

  getHourlyStats(date: Date): Observable<number[]> {
    const dateOnly = new Date(date.getFullYear(), date.getMonth(), date.getDate());
    const params = new HttpParams().set('date', this.toLocalISO(dateOnly));
    return this.http.get<number[]>(`${this.base}/stats/hourly`, { params });
  }

  getDailyStats(startDate: Date, days: number): Observable<GymDailyStatsResponseDto> {
    const params = new HttpParams()
      .set('startDate', this.toLocalISO(startDate))
      .set('days', days.toString());
    return this.http.get<GymDailyStatsResponseDto>(`${this.base}/stats`, { params });
  }

  getCurrentUsers(): Observable<CurrentUsersResponse> {
    return this.http.get<CurrentUsersResponse>(`${this.statsBase}/current-users`);
  }

  getVisitStats(period: StatsPeriod): Observable<AdminStatsPoint[]> {
    const params = new HttpParams().set('period', period);
    return this.http.get<AdminStatsPoint[]>(`${this.statsBase}/visits`, { params });
  }

  getRevenueStats(period: StatsPeriod): Observable<AdminStatsPoint[]> {
    const params = new HttpParams().set('period', period);
    return this.http.get<AdminStatsPoint[]>(`${this.statsBase}/revenue`, { params });
  }

  getBusinessOverview(period: StatsPeriod, limit = 5): Observable<BusinessOverviewStats> {
    const params = new HttpParams()
      .set('period', period)
      .set('limit', limit.toString());
    return this.http.get<BusinessOverviewStats>(`${this.statsBase}/business-overview`, { params });
  }
}
