import { ChangeDetectorRef, Injectable, OnInit, inject } from '@angular/core';
import {
  TrainerAvailability,
  TrainerProfile,
  TrainingService,
} from '../../training/data-access/training.api';
import { GymSettings, GymSettingsService } from '../../gym/data-access/gym-settings.api';
import { apiErrorMessage } from '../../../core/http/api-error.util';

@Injectable()
export class AvailabilityFacade implements OnInit {
  private readonly trainingService = inject(TrainingService);
  private readonly gymSettingsService = inject(GymSettingsService);
  private readonly cdr = inject(ChangeDetectorRef);

  trainerProfile: TrainerProfile | null = null;
  gymSettings: GymSettings | null = null;
  availability: TrainerAvailability[] = [];
  selectedDate: Date | null = null;
  selectedStartTime = '09:00';
  selectedDurationMinutes = 60;
  selectedWorkDays = [1, 2, 3, 4, 5];
  workStartTime = '09:00';
  workEndTime = '17:00';
  workDurationMinutes = 60;
  generateDaysAhead = 14;
  isLoading = false;
  isSaving = false;
  isGenerating = false;
  actionId: number | null = null;
  currentPage = 1;
  readonly pageSize = 10;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  readonly minDate = new Date();
  readonly maxDate = (() => {
    const date = new Date(this.minDate);
    date.setDate(date.getDate() + 30);
    return date;
  })();
  readonly weekDays = [
    { label: 'Pon', value: 1 },
    { label: 'Uto', value: 2 },
    { label: 'Sre', value: 3 },
    { label: 'Cet', value: 4 },
    { label: 'Pet', value: 5 },
    { label: 'Sub', value: 6 },
    { label: 'Ned', value: 0 },
  ];
  timeOptions = this.buildTimeOptions();
  readonly durationOptions = [
    { label: '30 min', value: 30 },
    { label: '45 min', value: 45 },
    { label: '60 min', value: 60 },
    { label: '90 min', value: 90 },
  ];

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.availability.length / this.pageSize));
  }

  get pagedAvailability(): TrainerAvailability[] {
    const start = (this.currentPage - 1) * this.pageSize;
    return this.availability.slice(start, start + this.pageSize);
  }

  get pageNumbers(): number[] {
    return Array.from({ length: this.totalPages }, (_, index) => index + 1);
  }

  ngOnInit(): void {
    this.loadGymSettings();
    this.loadProfile();
  }

  loadGymSettings(): void {
    this.gymSettingsService.get().subscribe({
      next: settings => {
        this.gymSettings = settings;
        this.timeOptions = this.buildTimeOptions(settings.openTime, settings.closeTime);
        this.selectedStartTime = settings.openTime;
        this.workStartTime = settings.openTime;
        this.workEndTime = settings.closeTime;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Gym settings load error:', err);
        this.gymSettings = null;
        this.cdr.detectChanges();
      },
    });
  }

  loadProfile(): void {
    this.isLoading = true;
    this.errorMessage = null;

    this.trainingService.getMyTrainerProfile().subscribe({
      next: profile => {
        this.trainerProfile = profile;
        this.loadAvailability();
      },
      error: err => {
        console.error('Trainer profile me error:', err);
        this.errorMessage = apiErrorMessage(err, 'Profil trenera nije pronađen.');
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  loadAvailability(): void {
    if (!this.trainerProfile) return;

    this.trainingService.getAvailabilityByTrainer(this.trainerProfile.id).subscribe({
      next: availability => {
        this.availability = availability.sort(
          (a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime()
        );
        this.currentPage = Math.min(this.currentPage, this.totalPages);
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Availability load error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri učitavanju termina.');
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  toggleWorkDay(day: number): void {
    if (this.selectedWorkDays.includes(day)) {
      this.selectedWorkDays = this.selectedWorkDays.filter(item => item !== day);
    } else {
      this.selectedWorkDays = [...this.selectedWorkDays, day].sort((a, b) => a - b);
    }
  }

  setPage(page: number): void {
    this.currentPage = Math.min(Math.max(page, 1), this.totalPages);
  }

  generateWorkingHours(): void {
    if (!this.trainerProfile || this.isGenerating || this.isSaving) return;

    if (this.selectedWorkDays.length === 0) {
      this.errorMessage = 'Izaberi bar jedan radni dan.';
      return;
    }

    const slots = this.buildWorkingHourSlots();

    if (slots.length === 0) {
      this.errorMessage ??= 'Nema novih termina za izabrano radno vreme.';
      return;
    }

    this.isGenerating = true;
    this.errorMessage = null;
    this.successMessage = null;

    this.trainingService.createAvailabilitiesBulk({
      trainerProfileId: this.trainerProfile.id,
      slots: slots.map(slot => ({
        startTime: slot.start.toISOString(),
        endTime: slot.end.toISOString(),
      })),
    }).subscribe({
      next: result => {
        this.successMessage = result.skippedCount > 0
          ? `Napravljeno ${result.createdCount} termina. Preskoceno ${result.skippedCount} termina koji se preklapaju ili nisu validni.`
          : `Napravljeno ${result.createdCount} termina iz radnog vremena.`;
        this.isGenerating = false;
        globalThis.window?.scrollTo({ top: 0, behavior: 'smooth' });
        this.loadAvailability();
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Working hours generate error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri kreiranju termina iz radnog vremena.');
        this.isGenerating = false;
        this.cdr.detectChanges();
      },
    });
  }

  createAvailability(): void {
    if (!this.trainerProfile || this.isSaving || this.isGenerating) return;

    if (!this.selectedDate || !this.selectedStartTime) {
      this.errorMessage = 'Izaberi datum i vreme termina.';
      return;
    }

    if (this.selectedDate.getTime() > this.maxDate.getTime()) {
      this.errorMessage = 'Termin se može dodati najviše 30 dana unapred.';
      return;
    }

    const start = this.combineDateAndTime(this.selectedDate, this.selectedStartTime);
    const end = new Date(start.getTime() + this.selectedDurationMinutes * 60_000);

    if (start.getTime() <= Date.now()) {
      this.errorMessage = 'Termin ne moze biti u proslosti.';
      return;
    }

    if (!this.isWithinGymWorkingHours(start, end)) {
      this.errorMessage = this.gymWorkingHoursMessage();
      return;
    }

    this.isSaving = true;
    this.errorMessage = null;
    this.successMessage = null;

    this.trainingService.createAvailability({
      trainerProfileId: this.trainerProfile.id,
      startTime: start.toISOString(),
      endTime: end.toISOString(),
    }).subscribe({
      next: () => {
        this.successMessage = 'Termin je dodat.';
        this.selectedDate = null;
        this.selectedStartTime = this.gymSettings?.openTime ?? '09:00';
        this.selectedDurationMinutes = 60;
        this.isSaving = false;
        globalThis.window?.scrollTo({ top: 0, behavior: 'smooth' });
        this.loadAvailability();
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Availability create error:', err);
        this.errorMessage = this.translateAvailabilityError(
          apiErrorMessage(err, 'Greška pri dodavanju termina.')
        );
        this.isSaving = false;
        this.cdr.detectChanges();
      },
    });
  }

  private translateAvailabilityError(message: string): string {
    const translations: Record<string, string> = {
      'Trainer already has an overlapping availability.':
        'Trener već ima termin koji se preklapa sa izabranim vremenom.',
    };

    return translations[message] ?? message;
  }

  deleteAvailability(slot: TrainerAvailability): void {
    this.actionId = slot.id;
    this.errorMessage = null;
    this.successMessage = null;

    this.trainingService.deleteAvailability(slot.id).subscribe({
      next: () => {
        this.successMessage = 'Termin je obrisan.';
        this.actionId = null;
        this.loadAvailability();
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Availability delete error:', err);
        this.errorMessage = apiErrorMessage(err, 'Termin ne moze biti obrisan.');
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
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

  private buildTimeOptions(openTime = '06:00', closeTime = '23:00'): string[] {
    const options: string[] = [];
    const openMinutes = this.timeToMinutes(openTime);
    const closeMinutes = this.timeToMinutes(closeTime);

    for (let minutes = openMinutes; minutes <= closeMinutes; minutes += 30) {
      const hour = Math.floor(minutes / 60);
      const minute = minutes % 60;
      options.push(`${hour.toString().padStart(2, '0')}:${minute.toString().padStart(2, '0')}`);
    }

    if (!options.includes(closeTime)) {
      options.push(closeTime);
    }

    return options;
  }

  private isWithinGymWorkingHours(start: Date, end: Date): boolean {
    if (!this.gymSettings) return true;

    const openMinutes = this.timeToMinutes(this.gymSettings.openTime);
    const closeMinutes = this.timeToMinutes(this.gymSettings.closeTime);
    const startMinutes = start.getHours() * 60 + start.getMinutes();
    const endMinutes = end.getHours() * 60 + end.getMinutes();

    return startMinutes >= openMinutes && endMinutes <= closeMinutes;
  }

  private gymWorkingHoursMessage(): string {
    if (!this.gymSettings) return 'Termin mora biti u radnom vremenu teretane.';

    return `Termin mora biti u radnom vremenu teretane (${this.gymSettings.openTime} - ${this.gymSettings.closeTime}).`;
  }

  private buildWorkingHourSlots(): { start: Date; end: Date }[] {
    const startMinutes = this.timeToMinutes(this.workStartTime);
    const endMinutes = this.timeToMinutes(this.workEndTime);
    const slots: { start: Date; end: Date }[] = [];

    if (endMinutes <= startMinutes) {
      this.errorMessage = 'Kraj radnog vremena mora biti posle pocetka.';
      return slots;
    }

    if (this.workDurationMinutes <= 0) {
      this.errorMessage = 'Trajanje termina mora biti vece od 0.';
      return slots;
    }

    const today = new Date();
    today.setHours(0, 0, 0, 0);

    for (let offset = 0; offset < this.generateDaysAhead; offset++) {
      const date = new Date(today);
      date.setDate(today.getDate() + offset);

      if (!this.selectedWorkDays.includes(date.getDay())) continue;

      for (
        let minutes = startMinutes;
        minutes + this.workDurationMinutes <= endMinutes;
        minutes += this.workDurationMinutes
      ) {
        const start = new Date(date);
        start.setHours(Math.floor(minutes / 60), minutes % 60, 0, 0);

        const end = new Date(start);
        end.setMinutes(start.getMinutes() + this.workDurationMinutes);

        if (start.getTime() > Date.now()) {
          slots.push({ start, end });
        }
      }
    }

    return slots;
  }

  private timeToMinutes(time: string): number {
    const [hours, minutes] = time.split(':').map(Number);
    return hours * 60 + minutes;
  }

  private combineDateAndTime(date: Date, time: string): Date {
    const [hours, minutes] = time.split(':').map(Number);
    const result = new Date(date);
    result.setHours(hours, minutes, 0, 0);
    return result;
  }
}
