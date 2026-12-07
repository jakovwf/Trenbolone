import { ChangeDetectorRef, Injectable, OnInit, inject } from '@angular/core';
import {
  TrainerProfile,
  TrainingAppointment,
  TrainingService,
} from '../../training/data-access/training.api';
import { Observable } from 'rxjs';
import { apiErrorMessage } from '../../../core/http/api-error.util';

@Injectable()
export class AppointmentsFacade implements OnInit {
  private readonly trainingService = inject(TrainingService);
  private readonly cdr = inject(ChangeDetectorRef);

  trainerProfile: TrainerProfile | null = null;
  appointments: TrainingAppointment[] = [];
  isLoading = false;
  actionId: number | null = null;
  currentPage = 1;
  readonly pageSize = 10;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.appointments.length / this.pageSize));
  }

  get pagedAppointments(): TrainingAppointment[] {
    const start = (this.currentPage - 1) * this.pageSize;
    return this.appointments.slice(start, start + this.pageSize);
  }

  get pageNumbers(): number[] {
    return Array.from({ length: this.totalPages }, (_, index) => index + 1);
  }

  ngOnInit(): void {
    this.loadProfile();
  }

  loadProfile(): void {
    this.isLoading = true;
    this.errorMessage = null;

    this.trainingService.getMyTrainerProfile().subscribe({
      next: profile => {
        this.trainerProfile = profile;
        this.loadAppointments();
      },
      error: err => {
        console.error('Trainer profile me error:', err);
        this.errorMessage = apiErrorMessage(err, 'Profil trenera nije pronađen.');
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  loadAppointments(): void {
    if (!this.trainerProfile) return;

    this.trainingService.getAppointmentsByTrainer(this.trainerProfile.id).subscribe({
      next: appointments => {
        this.appointments = appointments.sort(
          (a, b) => new Date(b.startTime).getTime() - new Date(a.startTime).getTime()
        );
        this.currentPage = Math.min(this.currentPage, this.totalPages);
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Trainer appointments load error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri učitavanju zakazanih treninga.');
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  setPage(page: number): void {
    this.currentPage = Math.min(Math.max(page, 1), this.totalPages);
  }

  accept(appointment: TrainingAppointment): void {
    this.runAction(appointment.id, () => this.trainingService.acceptAppointment(appointment.id), 'Trening je prihvacen.');
  }

  complete(appointment: TrainingAppointment): void {
    this.runAction(appointment.id, () => this.trainingService.completeAppointment(appointment.id), 'Trening je završen.');
  }

  cancel(appointment: TrainingAppointment): void {
    this.runAction(appointment.id, () => this.trainingService.cancelAppointment(appointment.id), 'Trening je otkazan.');
  }

  canAccept(appointment: TrainingAppointment): boolean {
    return appointment.status === 'Zakazano';
  }

  canComplete(appointment: TrainingAppointment): boolean {
    return ['Zakazano', 'Prihvaceno'].includes(appointment.status) &&
      new Date(appointment.startTime).getTime() <= Date.now();
  }

  canCancel(appointment: TrainingAppointment): boolean {
    return ['Zakazano', 'Prihvaceno'].includes(appointment.status);
  }

  statusLabel(status: string): string {
    const labels: Record<string, string> = {
      Zakazano: 'Zakazano',
      Prihvaceno: 'Prihvaceno',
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

  private runAction(
    appointmentId: number,
    action: () => Observable<unknown>,
    successMessage: string
  ): void {
    this.actionId = appointmentId;
    this.errorMessage = null;
    this.successMessage = null;

    action().subscribe({
      next: () => {
        this.successMessage = successMessage;
        this.actionId = null;
        this.loadAppointments();
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Trainer appointment action error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri izmeni treninga.');
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }

}
