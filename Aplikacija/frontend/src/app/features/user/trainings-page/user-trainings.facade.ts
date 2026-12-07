import { ChangeDetectorRef, Injectable, OnInit, inject } from '@angular/core';
import { AuthService } from '../../../core/auth/auth-service';
import { TrainingAppointment, TrainingService } from '../../training/data-access/training.api';
import { apiErrorMessage } from '../../../core/http/api-error.util';

@Injectable()
export class UserTrainingsFacade implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly trainingService = inject(TrainingService);
  private readonly cdr = inject(ChangeDetectorRef);

  appointments: TrainingAppointment[] = [];
  isLoading = false;
  currentPage = 1;
  totalPages = 1;
  totalCount = 0;
  readonly pageSize = 10;
  actionId: number | null = null;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  ngOnInit(): void {
    this.loadAppointments();
  }

  loadAppointments(): void {
    this.loadPage(1, true);
  }

  get pageNumbers(): Array<number | 'ellipsis'> {
    if (this.totalPages <= 7) {
      return Array.from({ length: this.totalPages }, (_, index) => index + 1);
    }

    const visible = [...new Set([1, this.currentPage - 1, this.currentPage, this.currentPage + 1, this.totalPages])]
      .filter(page => page >= 1 && page <= this.totalPages)
      .sort((a, b) => a - b);
    const pages: Array<number | 'ellipsis'> = [];

    visible.forEach((page, index) => {
      if (index > 0 && page - visible[index - 1] > 1) pages.push('ellipsis');
      pages.push(page);
    });

    return pages;
  }

  setPage(page: number): void {
    if (page < 1 || page > this.totalPages || page === this.currentPage || this.isLoading) return;
    this.loadPage(page, false);
  }

  private loadPage(page: number, reset: boolean): void {
    const user = this.authService.currentUser();
    if (!user) {
      this.errorMessage = 'Korisnik nije učitan.';
      return;
    }

    this.isLoading = true;
    this.errorMessage = null;
    if (reset) this.successMessage = null;

    this.trainingService.getAppointmentsByUserPaged(user.id, page, this.pageSize).subscribe({
      next: response => {
        this.appointments = response.items
          .filter(appointment => appointment.status !== 'Otkazano')
          .sort((a, b) => new Date(b.startTime).getTime() - new Date(a.startTime).getTime());
        this.currentPage = response.page;
        this.totalPages = Math.max(response.totalPages, 1);
        this.totalCount = response.totalCount;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('User trainings load error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri učitavanju treninga.');
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  cancel(appointment: TrainingAppointment): void {
    this.actionId = appointment.id;
    this.errorMessage = null;
    this.successMessage = null;

    this.trainingService.cancelAppointment(appointment.id).subscribe({
      next: () => {
        this.successMessage = 'Trening je otkazan.';
        this.actionId = null;
        this.loadAppointments();
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('User training cancel error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri otkazivanju treninga.');
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }

  canCancel(appointment: TrainingAppointment): boolean {
    return ['Zakazano', 'Prihvaceno'].includes(appointment.status) &&
      new Date(appointment.startTime).getTime() > Date.now();
  }

  statusLabel(status: string): string {
    const labels: Record<string, string> = {
      Zakazano: 'Zakazano',
      Prihvaceno: 'Prihvaćeno',
      Otkazano: 'Otkazano',
      Zavrseno: 'Završeno',
    };

    return labels[status] ?? status;
  }

  statusClass(status: string): string {
    const classes: Record<string, string> = {
      Zakazano: 'status-pending',
      Prihvaceno: 'status-accepted',
      Otkazano: 'status-cancelled',
      Zavrseno: 'status-completed',
    };

    return classes[status] ?? 'status-pending';
  }

}
