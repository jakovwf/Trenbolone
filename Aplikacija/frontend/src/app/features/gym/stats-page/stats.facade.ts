import { ChangeDetectorRef, Directive, OnDestroy, OnInit, QueryList, ViewChildren } from '@angular/core';
import { BaseChartDirective } from 'ng2-charts';
import { ChartConfiguration } from 'chart.js';
import { Subscription, forkJoin, of, timeout } from 'rxjs';
import { catchError, finalize } from 'rxjs/operators';
import { BusinessOverviewStats, GymAccessLog, StatsPeriod } from '../data-access/gym-stats.api';

@Directive()
export class StatsFacade implements OnInit, OnDestroy {
  @ViewChildren(BaseChartDirective)
  charts?: QueryList<BaseChartDirective>;

  selectedPeriod: StatsPeriod = 'month';
  currentUsers = 0;
  totalVisits = 0;
  totalRevenue = 0;
  businessOverview: BusinessOverviewStats = this.emptyBusinessOverview();
  isLoading = false;
  errorMessage: string | null = null;

  private sub?: Subscription;

  visitsChartData: ChartConfiguration<'line'>['data'] = { labels: [], datasets: [] };
  revenueChartData: ChartConfiguration<'bar'>['data'] = { labels: [], datasets: [] };
  revenueBreakdownChartData: ChartConfiguration<'doughnut'>['data'] = { labels: [], datasets: [] };
  membershipDistributionChartData: ChartConfiguration<'doughnut'>['data'] = { labels: [], datasets: [] };
  topProductsChartData: ChartConfiguration<'bar'>['data'] = { labels: [], datasets: [] };
  topMembershipsChartData: ChartConfiguration<'bar'>['data'] = { labels: [], datasets: [] };

  visitsChartOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        labels: { color: '#f4f4f4' },
      },
    },
    scales: {
      x: {
        ticks: { color: '#a2a2a2' },
        grid: { color: '#2d3328' },
      },
      y: {
        beginAtZero: true,
        ticks: { color: '#a2a2a2' },
        grid: { color: '#2d3328' },
      },
    },
  };

  revenueChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        labels: { color: '#f4f4f4' },
      },
    },
    scales: {
      x: {
        ticks: { color: '#a2a2a2' },
        grid: { color: '#2d3328' },
      },
      y: {
        beginAtZero: true,
        ticks: { color: '#a2a2a2' },
        grid: { color: '#2d3328' },
      },
    },
  };

  compactBarChartOptions: ChartConfiguration<'bar'>['options'] = {
    indexAxis: 'y',
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        labels: { color: '#f4f4f4' },
      },
    },
    scales: {
      x: {
        beginAtZero: true,
        ticks: { color: '#a2a2a2' },
        grid: { color: '#2d3328' },
      },
      y: {
        ticks: {
          color: '#a2a2a2',
          maxTicksLimit: 10,
          callback: function(value: any, index: number) {
            const label = (this as any).getLabelForValue(value);
            if (label && label.length > 18) {
              return label.match(/.{1,18}(\s|$)/g)?.map((s: string) => s.trim()) ?? label;
            }
            return label;
          }
        },
        grid: { color: '#2d3328' },
        afterFit: (axis: any) => { axis.width = 160; },
      },
    },
  };

  doughnutChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'bottom',
        labels: { color: '#f4f4f4' },
      },
    },
  };

  constructor(
    private statsService: GymAccessLog,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadCurrentUsers();
    this.loadStats();
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  changePeriod(period: StatsPeriod): void {
    if (this.selectedPeriod === period || this.isLoading) return;

    this.selectedPeriod = period;
    this.loadCurrentUsers();
    this.loadStats();
  }

  public refreshStats(): void {
    this.loadCurrentUsers();
    this.loadStats();
  }

  private loadCurrentUsers(): void {
    this.statsService.getCurrentUsers().pipe(
      timeout(10000),
      catchError(err => {
        console.error('Current users error:', err);
        return of({ currentUsers: 0 });
      })
    ).subscribe({
      next: (res) => {
        this.currentUsers = res.currentUsers;
        this.cdr.detectChanges();
      },
    });
  }

  private loadStats(): void {
    this.sub?.unsubscribe();
    this.isLoading = true;
    this.errorMessage = null;

    this.sub = forkJoin({
      visits: this.statsService.getVisitStats(this.selectedPeriod).pipe(
        timeout(10000),
        catchError(err => {
          console.error('Visits stats error:', err);
          return of([]);
        })
      ),
      revenue: this.statsService.getRevenueStats(this.selectedPeriod).pipe(
        timeout(10000),
        catchError(err => {
          console.error('Revenue stats error:', err);
          return of([]);
        })
      ),
      business: this.statsService.getBusinessOverview(this.selectedPeriod).pipe(
        timeout(10000),
        catchError(err => {
          console.error('Business stats error:', err);
          return of(this.emptyBusinessOverview());
        })
      ),
    }).pipe(
      finalize(() => {
        this.isLoading = false;
        this.cdr.detectChanges();
      })
    ).subscribe({
      next: ({ visits, revenue, business }) => {
        this.totalVisits = visits.reduce((sum, item) => sum + item.value, 0);
        this.totalRevenue = revenue.reduce((sum, item) => sum + item.value, 0);
        this.businessOverview = business;

        this.visitsChartData = {
          labels: visits.map(x => x.label),
          datasets: [
            {
              label: 'Posete',
              data: visits.map(x => x.value),
              borderColor: '#b6ff00',
              backgroundColor: 'rgba(182, 255, 0, 0.14)',
              pointBackgroundColor: '#b6ff00',
              pointBorderColor: '#b6ff00',
              fill: true,
              tension: 0.35,
            },
          ],
        };

        this.revenueChartData = {
          labels: revenue.map(x => x.label),
          datasets: [
            {
              label: 'Prihod RSD',
              data: revenue.map(x => x.value),
              backgroundColor: 'rgba(106, 174, 255, 0.75)',
              borderColor: '#6aaeff',
              borderWidth: 1,
            },
          ],
        };

        this.revenueBreakdownChartData = {
          labels: ['Proizvodi', 'Članarine'],
          datasets: [
            {
              data: [
                business.revenueBreakdown.productRevenue,
                business.revenueBreakdown.membershipRevenue,
              ],
              backgroundColor: ['#6aaeff', '#b6ff00'],
              borderColor: ['#6aaeff', '#b6ff00'],
            },
          ],
        };

        this.membershipDistributionChartData = {
          labels: business.membershipDistribution.map(x => x.name),
          datasets: [
            {
              data: business.membershipDistribution.map(x => x.activeUsers),
              backgroundColor: ['#b6ff00', '#6aaeff', '#ffcc66', '#ff7d7d', '#b68cff'],
              borderColor: '#151715',
            },
          ],
        };

        this.topProductsChartData = {
          labels: business.topProducts.map(x => x.name),
          datasets: [
            {
              label: 'Prodato komada',
              data: business.topProducts.map(x => x.quantitySold),
              backgroundColor: 'rgba(106, 174, 255, 0.75)',
              borderColor: '#6aaeff',
              borderWidth: 1,
            },
          ],
        };

        this.topMembershipsChartData = {
          labels: business.topMemberships.map(x => x.name),
          datasets: [
            {
              label: 'Prodato članarina',
              data: business.topMemberships.map(x => x.quantitySold),
              backgroundColor: 'rgba(182, 255, 0, 0.75)',
              borderColor: '#b6ff00',
              borderWidth: 1,
            },
          ],
        };

        this.cdr.detectChanges();

        setTimeout(() => {
          this.charts?.forEach(chart => chart.update());
          this.cdr.detectChanges();
        });
      },
      error: (err) => {
        console.error('Stats error:', err);
        this.errorMessage = 'Greška pri učitavanju statistike.';
      },
    });
  }

  formatMoney(value: number): string {
    return new Intl.NumberFormat('sr-Latn-RS', {
      style: 'decimal',
      maximumFractionDigits: 0,
    }).format(value) + '\u00A0RSD';
  }

  formatPercent(value: number): string {
    return `${value.toFixed(1)}%`;
  }

  printStats(): void {
    window.print();
  }

  downloadCsv(): void {
    const rows = [
      ['Sekcija', 'Naziv', 'Kolicina/korisnici', 'Prihod/procenat'],
      ['Rezime', 'Trenutno u teretani', this.currentUsers, ''],
      ['Rezime', 'Ukupno poseta', this.totalVisits, ''],
      ['Rezime', 'Ukupan prihod', '', this.totalRevenue],
      ['Prihod', 'Proizvodi', '', this.businessOverview.revenueBreakdown.productRevenue],
      ['Prihod', 'Clanarine', '', this.businessOverview.revenueBreakdown.membershipRevenue],
      ['Prihod procenat', 'Proizvodi', '', this.businessOverview.revenueBreakdown.productRevenuePercent],
      ['Prihod procenat', 'Clanarine', '', this.businessOverview.revenueBreakdown.membershipRevenuePercent],
      ['Clanarine', 'Obnovili ovog meseca', this.businessOverview.membershipRenewals.renewedThisMonth, ''],
      ['Članarine', 'Nisu produžili ovog meseca', this.businessOverview.membershipRenewals.notRenewedThisMonth, ''],
      ...this.businessOverview.topProducts.map(item => ['Top proizvodi', item.name, item.quantitySold, item.revenue]),
      ...this.businessOverview.topMemberships.map(item => ['Top članarine', item.name, item.quantitySold, item.revenue]),
      ...this.businessOverview.membershipDistribution.map(item => ['Raspodela članarina', item.name, item.activeUsers, item.percent]),
    ];

    const csv = '\uFEFF' + rows
      .map(row => row.map(value => this.csvCell(value)).join(';'))
      .join('\r\n');
    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');

    link.href = url;
    link.download = `statistika-${this.selectedPeriod}-${new Date().toISOString().slice(0, 10)}.csv`;
    link.click();
    URL.revokeObjectURL(url);
  }

  private csvCell(value: string | number): string {
    const normalized = String(value).replace(/"/g, '""');
    return `"${normalized}"`;
  }

  private emptyBusinessOverview(): BusinessOverviewStats {
    return {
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
  }
}
