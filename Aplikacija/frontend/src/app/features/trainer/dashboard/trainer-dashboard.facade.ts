import { ChangeDetectorRef, Injectable, OnInit, inject } from '@angular/core';
import { AuthService } from '../../../core/auth/auth-service';
import {
  TrainerProfile,
  TrainingAppointment,
  TrainingService,
} from '../../training/data-access/training.api';
import { apiErrorMessage } from '../../../core/http/api-error.util';

@Injectable()
export class TrainerDashboardFacade implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly trainingService = inject(TrainingService);
  private readonly cdr = inject(ChangeDetectorRef);

  trainerProfile: TrainerProfile | null = null;
  appointments: TrainingAppointment[] = [];
  isLoading = false;
  errorMessage: string | null = null;

  get upcomingAppointments(): TrainingAppointment[] {
    const now = Date.now();
    return this.appointments
      .filter(appointment =>
        ['Zakazano', 'Prihvaceno'].includes(appointment.status) &&
        new Date(appointment.startTime).getTime() >= now
      )
      .sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime())
      .slice(0, 5);
  }

  get profileImageUrl(): string | null {
    return this.trainerProfile?.profileImageUrl ?? this.authService.currentUser()?.profile_img_url ?? null;
  }

  get scheduledCount(): number {
    return this.appointments.filter(item => item.status === 'Zakazano').length;
  }

  get acceptedCount(): number {
    return this.appointments.filter(item => item.status === 'Prihvaceno').length;
  }

  get completedCount(): number {
    return this.appointments.filter(item => item.status === 'Zavrseno').length;
  }

  ngOnInit(): void {
    this.loadDashboard();
  }

  loadDashboard(): void {
    this.isLoading = true;
    this.errorMessage = null;

    this.trainingService.getMyTrainerProfile().subscribe({
      next: profile => {
        this.trainerProfile = profile;
        this.loadAppointments(profile.id);
      },
      error: err => {
        console.error('Trainer dashboard profile error:', err);
        this.errorMessage = apiErrorMessage(err, 'Trenerski profil nije pronađen.');
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  private loadAppointments(trainerProfileId: number): void {
    this.trainingService.getAppointmentsByTrainer(trainerProfileId).subscribe({
      next: appointments => {
        this.appointments = appointments;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Trainer dashboard appointments error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri učitavanju treninga.');
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

}
