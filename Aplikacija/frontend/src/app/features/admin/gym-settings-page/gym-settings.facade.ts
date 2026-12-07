import { ChangeDetectorRef, DOCUMENT, Injectable, OnInit, inject } from '@angular/core';
import {
  GymSettings,
  GymSettingsFormValue,
  GymSettingsService,
} from '../../gym/data-access/gym-settings.api';
import { apiErrorMessage } from '../../../core/http/api-error.util';

@Injectable()
export class GymSettingsFacade implements OnInit {
  private readonly gymSettingsService = inject(GymSettingsService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly document = inject(DOCUMENT);

  settings: GymSettings | null = null;
  form: GymSettingsFormValue = this.emptyForm();
  isLoading = false;
  isSaving = false;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  ngOnInit(): void {
    this.loadSettings();
  }

  loadSettings(): void {
    this.isLoading = true;
    this.errorMessage = null;
    this.successMessage = null;

    this.gymSettingsService.get().subscribe({
      next: settings => {
        this.settings = settings;
        this.form = this.mapToForm(settings);
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Gym settings load error:', err);
        this.errorMessage = 'Greška pri učitavanju podataka teretane.';
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  save(): void {
    this.errorMessage = null;
    this.successMessage = null;

    if (this.timeToMinutes(this.form.closeTime) <= this.timeToMinutes(this.form.openTime)) {
      this.errorMessage = 'Kraj radnog vremena mora biti posle početka.';
      return;
    }

    this.isSaving = true;

    this.gymSettingsService.update(this.form).subscribe({
      next: settings => {
        this.settings = settings;
        this.form = this.mapToForm(settings);
        this.successMessage = 'Podaci teretane su sačuvani.';
        this.isSaving = false;
        this.cdr.detectChanges();
        setTimeout(() => this.document.getElementById('gym-settings-page-top')?.scrollIntoView({
          behavior: 'smooth',
          block: 'start',
        }));
      },
      error: err => {
        console.error('Gym settings save error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri čuvanju podataka teretane.');
        this.isSaving = false;
        this.cdr.detectChanges();
      },
    });
  }

  private mapToForm(settings: GymSettings): GymSettingsFormValue {
    return {
      name: settings.name,
      description: settings.description,
      address: settings.address,
      city: settings.city,
      phone: settings.phone,
      email: settings.email,
      openTime: settings.openTime,
      closeTime: settings.closeTime,
      mapEmbedUrl: settings.mapEmbedUrl,
    };
  }

  private emptyForm(): GymSettingsFormValue {
    return {
      name: '',
      description: '',
      address: '',
      city: '',
      phone: '',
      email: '',
      openTime: '06:00',
      closeTime: '23:00',
      mapEmbedUrl: '',
    };
  }

  private timeToMinutes(time: string): number {
    const [hours, minutes] = time.split(':').map(Number);
    return hours * 60 + minutes;
  }

}
