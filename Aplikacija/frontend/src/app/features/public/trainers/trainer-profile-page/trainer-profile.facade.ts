import { ChangeDetectorRef, Injectable, OnInit, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../../../core/auth/auth-service';
import {
  TrainerAvailability,
  TrainerProfile,
  TrainingAppointment,
  TrainingService,
} from '../../../training/data-access/training.api';
import { apiErrorMessage } from '../../../../core/http/api-error.util';
import { ToastService } from '../../../../shared/services/toast.service';

@Injectable()
export class TrainerProfileFacade implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  private readonly trainingService = inject(TrainingService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly title = inject(Title);
  private readonly toastService = inject(ToastService);

  trainer: TrainerProfile | null = null;
  availability: TrainerAvailability[] = [];
  isLoading = false;
  bookingId: number | null = null;
  cancellingAppointmentId: number | null = null;
  errorMessage: string | null = null;
  selectedDateKey: string | null = null;
  weeklyAppointmentCounts = new Map<string, number>();
  appointmentsByAvailabilityId = new Map<number, TrainingAppointment>();
  readonly weeklyLimit = 3;

  get selectedWeekLimitReached(): boolean {
    const selectedSlot = this.selectedSlots[0];
    return selectedSlot ? this.weeklyLimitReachedFor(selectedSlot) : false;
  }

  get selectedWeekAppointmentCount(): number {
    const selectedSlot = this.selectedSlots[0];
    return selectedSlot ? this.appointmentCountFor(selectedSlot) : 0;
  }


  get availableSlots(): TrainerAvailability[] {
    const now = Date.now();
    return this.availability
      .filter(slot => slot.isAvailable && new Date(slot.startTime).getTime() > now)
      .sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime());
  }

  get futureSlots(): TrainerAvailability[] {
    const now = Date.now();
    return this.availability
      .filter(slot => new Date(slot.startTime).getTime() > now)
      .sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime());
  }

  get calendarDays(): { key: string; date: Date; slots: TrainerAvailability[]; availableCount: number }[] {
    const grouped = new Map<string, TrainerAvailability[]>();

    for (const slot of this.futureSlots) {
      const key = this.dateKey(slot.startTime);
      grouped.set(key, [...(grouped.get(key) ?? []), slot]);
    }

    return Array.from(grouped.entries()).map(([key, slots]) => ({
      key,
      date: new Date(`${key}T00:00:00`),
      slots,
      availableCount: slots.filter(slot => slot.isAvailable).length,
    }));
  }

  get selectedSlots(): TrainerAvailability[] {
    if (!this.selectedDateKey) return this.futureSlots.slice(0, 6);
    return this.futureSlots.filter(slot => this.dateKey(slot.startTime) === this.selectedDateKey);
  }

  ngOnInit(): void {
    const slug = this.route.snapshot.paramMap.get('username') ?? this.route.snapshot.paramMap.get('id');
    if (!slug) {
      this.router.navigate(['/trainers']);
      return;
    }

    this.loadTrainer(slug);
  }

  loadTrainer(slug: string): void {
    this.isLoading = true;
    this.errorMessage = null;

    const request = /^\d+$/.test(slug)
      ? this.trainingService.getTrainer(Number(slug))
      : this.trainingService.getTrainerByUsername(slug);

    request.subscribe({
      next: trainer => {
        this.trainer = trainer;
        this.title.setTitle(`${trainer.trainerFullName ?? 'Profil trenera'} | Trenbolone`);
        this.loadAvailability(trainer.id);
      },
      error: err => {
        console.error('Trainer profile load error:', err);
        this.showError(apiErrorMessage(err, 'Greška pri učitavanju profila trenera.'));
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  loadAvailability(trainerProfileId: number, preferredDateKey: string | null = this.selectedDateKey): void {
    this.trainingService.getAvailabilityByTrainer(trainerProfileId).subscribe({
      next: availability => {
        this.availability = availability;
        const preferredDateExists = preferredDateKey
          ? this.calendarDays.some(day => day.key === preferredDateKey)
          : false;
        this.selectedDateKey = preferredDateExists
          ? preferredDateKey
          : this.calendarDays.find(day => day.availableCount > 0)?.key ?? this.calendarDays[0]?.key ?? null;
        this.isLoading = false;
        this.cdr.detectChanges();
        const user = this.authService.currentUser();
        if (user?.type === 'Korisnik') {
          this.trainingService.getAppointmentsByUser(user.id).subscribe({
            next: appointments => {
              const counts = new Map<string, number>();
              for (const appointment of appointments) {
                if (appointment.status === 'Otkazano') continue;

                const week = this.weekKey(appointment.startTime);
                counts.set(week, (counts.get(week) ?? 0) + 1);
              }

              this.weeklyAppointmentCounts = counts;
              this.appointmentsByAvailabilityId = new Map(
                appointments
                  .filter(appointment => appointment.status !== 'Otkazano')
                  .map(appointment => [appointment.trainerAvailabilityId, appointment] as const),
              );
              this.cdr.detectChanges();
            },
            error: () => {}
         });
        }
        

      },
      error: err => {
        console.error('Trainer availability load error:', err);
        this.showError(apiErrorMessage(err, 'Greška pri učitavanju termina.'));
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  book(slot: TrainerAvailability): void {
    if (!slot.isAvailable) return;

    const user = this.authService.currentUser();

    if (!user) {
      this.router.navigate(['/auth/login'], {
        queryParams: {
          from: 'training',
          returnUrl: this.router.url,
        },
      });
      return;
    }

    if (user.type !== 'Korisnik') {
      this.showError('Samo korisnik može da zakaže trening.');
      return;
    }

    this.bookingId = slot.id;
    this.errorMessage = null;

    this.trainingService.bookAppointment(slot.id, user.id).subscribe({
      next: appointment => {
        this.toastService.success(
          `Trening kod ${appointment.trainerFullName} je zakazan.`,
          undefined,
          'bi bi-calendar-check',
        );
        this.bookingId = null;
        if (this.trainer) {
          this.loadAvailability(this.trainer.id, this.selectedDateKey);
        }
        this.cdr.detectChanges();
        
      },
      error: err => {
        console.error('Appointment booking error:', err);
        this.showError(apiErrorMessage(err, 'Termin više nije dostupan ili je došlo do greške.'));
        this.bookingId = null;
        this.cdr.detectChanges();
      },
    });
  }

  cancelAppointment(appointment: TrainingAppointment): void {
    if (!this.canCancelAppointment(appointment) || this.cancellingAppointmentId !== null) return;

    this.cancellingAppointmentId = appointment.id;
    this.trainingService.cancelAppointment(appointment.id).subscribe({
      next: () => {
        this.cancellingAppointmentId = null;
        this.toastService.success('Trening je otkazan.', undefined, 'bi bi-calendar-x');
        if (this.trainer) {
          this.loadAvailability(this.trainer.id, this.selectedDateKey);
        }
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Appointment cancellation error:', err);
        this.cancellingAppointmentId = null;
        this.toastService.error(
          apiErrorMessage(err, 'Greška pri otkazivanju treninga.'),
          undefined,
          'bi bi-calendar-x',
        );
        this.cdr.detectChanges();
      },
    });
  }

  appointmentFor(slot: TrainerAvailability): TrainingAppointment | null {
    return this.appointmentsByAvailabilityId.get(slot.id) ?? null;
  }

  canCancelAppointment(appointment: TrainingAppointment): boolean {
    return ['Zakazano', 'Prihvaceno'].includes(appointment.status) &&
      new Date(appointment.startTime).getTime() > Date.now();
  }

  selectDate(key: string): void {
    this.selectedDateKey = key;
  }

  weeklyLimitReachedFor(slot: TrainerAvailability): boolean {
    return this.appointmentCountFor(slot) >= this.weeklyLimit;
  }

  private appointmentCountFor(slot: TrainerAvailability): number {
    return this.weeklyAppointmentCounts.get(this.weekKey(slot.startTime)) ?? 0;
  }

  private weekKey(value: string): string {
    const date = new Date(value);
    const dayFromMonday = (date.getUTCDay() + 6) % 7;
    date.setUTCDate(date.getUTCDate() - dayFromMonday);
    return date.toISOString().slice(0, 10);
  }

  private dateKey(value: string): string {
    return value.slice(0, 10);
  }

  private showError(message: string): void {
    this.errorMessage = message;
    globalThis.window?.scrollTo({ top: 0, behavior: 'smooth' });
  }

  private readErrorMessage(error: unknown, fallback: string): string {
    const response = error as { error?: string | { title?: string; message?: string; errors?: Record<string, string[]> } };
    const responseError = response.error;

    if (typeof responseError === 'string' && responseError.trim()) return responseError;
    if (responseError && typeof responseError !== 'string' && responseError.errors) {
      const messages = Object.values(responseError.errors).flat();
      if (messages.length > 0) return messages.join(' ');
    }
    if (responseError && typeof responseError !== 'string' && responseError.message) return responseError.message;
    if (responseError && typeof responseError !== 'string' && responseError.title) return responseError.title;

    return fallback;
  }
}
