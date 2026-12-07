import { ChangeDetectorRef, Injectable, OnInit, computed, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { of, switchMap } from 'rxjs';
import { AuthService } from '../../../core/auth/auth-service';
import { User } from '../../../core/auth/models/user.model';
import { TrainerProfile, TrainingService } from '../../training/data-access/training.api';
import { ProfileFormValue } from '../models/profile-form.model';
import { ProfileService } from '../data-access/profile.api';
import { apiErrorMessage } from '../../../core/http/api-error.util';

type PasswordField = 'currentPassword' | 'newPassword' | 'confirmPassword';

@Injectable()
export class ProfileFacade implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly profileService = inject(ProfileService);
  private readonly trainingService = inject(TrainingService);
  private readonly cdr = inject(ChangeDetectorRef);

  user = computed(() => this.authService.currentUser());
  isEditing = false;
  isEditingTrainerProfile = false;
  isSaving = false;
  isSavingTrainerProfile = false;
  isLoadingTrainerProfile = false;
  isDeleteAccountOpen = false;
  isDeletingAccount = false;
  isChangingPassword = false;
  passwordSubmitted = false;
  deleteConfirmation = '';
  passwordForm = {
    currentPassword: '',
    newPassword: '',
    confirmPassword: '',
  };
  passwordError: string | null = null;
  passwordSuccess: string | null = null;
  selectedProfileImage: File | null = null;
  trainerProfile: TrainerProfile | null = null;
  trainerForm = {
    bio: '',
    specializationsText: '',
    certificationsText: '',
  };
  errorMessage: string | null = null;
  successMessage: string | null = null;

  ngOnInit(): void {
    if (this.user()?.type === 'Trener') {
      this.loadTrainerProfile();
    }
  }

  startEdit(): void {
    this.isEditing = true;
    this.clearMessages();
  }

  cancelEdit(): void {
    this.isEditing = false;
    this.selectedProfileImage = null;
    this.clearMessages();
  }

  startTrainerProfileEdit(): void {
    if (!this.trainerProfile) return;

    this.trainerForm = {
      bio: this.trainerProfile.bio ?? '',
      specializationsText: this.trainerProfile.specializations.join(', '),
      certificationsText: this.trainerProfile.certifications.join(', '),
    };
    this.isEditingTrainerProfile = true;
    this.clearMessages();
  }

  cancelTrainerProfileEdit(): void {
    this.isEditingTrainerProfile = false;
    this.clearMessages();
  }

  saveProfile(value: ProfileFormValue): void {
    const user = this.user();

    if (!user) {
      return;
    }

    this.isSaving = true;
    this.clearMessages();

    this.profileService.updateProfile(user, value).pipe(
      switchMap(updatedUser => {
        if (!this.selectedProfileImage) {
          return of(updatedUser);
        }

        return this.profileService.updateProfileImage(user.id, this.selectedProfileImage);
      })
    ).subscribe({
      next: updatedUser => {
        if (!updatedUser) {
          this.errorMessage = 'Profil je sačuvan, ali osveženi podaci nisu učitani.';
          this.isSaving = false;
          this.cdr.detectChanges();
          return;
        }

        this.updateCurrentUser(updatedUser);
        if (this.trainerProfile) {
          this.trainerProfile = { ...this.trainerProfile, profileImageUrl: updatedUser.profile_img_url };
        }
        this.selectedProfileImage = null;
        this.successMessage = 'Profil je uspešno ažuriran.';
        this.isEditing = false;
        this.isSaving = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Profile update error:', err);
        this.errorMessage = 'Greška pri čuvanju profila.';
        this.isSaving = false;
        this.cdr.detectChanges();
      },
    });
  }

  saveTrainerProfile(): void {
    if (!this.trainerProfile) return;

    this.isSavingTrainerProfile = true;
    this.clearMessages();

    this.trainingService.updateTrainerProfile(this.trainerProfile.id, {
      bio: this.trainerForm.bio.trim(),
      specializations: this.parseList(this.trainerForm.specializationsText),
      certifications: this.parseList(this.trainerForm.certificationsText),
    }).subscribe({
      next: updated => {
        this.trainerProfile = updated;
        this.isEditingTrainerProfile = false;
        this.isSavingTrainerProfile = false;
        this.successMessage = 'Trenerski profil je ažuriran.';
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Trainer profile update error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri čuvanju trenerskog profila.');
        this.isSavingTrainerProfile = false;
        this.cdr.detectChanges();
      },
    });
  }

  selectProfileImage(image: File): void {
    this.selectedProfileImage = image;
    this.clearMessages();
  }

  passwordFieldError(field: PasswordField): string | null {
    if (!this.passwordSubmitted) return null;

    const value = this.passwordForm[field];
    if (!value) {
      return field === 'currentPassword'
        ? 'Unesi trenutnu lozinku.'
        : field === 'newPassword'
          ? 'Unesi novu lozinku.'
          : 'Potvrdi novu lozinku.';
    }

    if (field === 'newPassword' && value.length < 8) {
      return 'Nova lozinka mora imati najmanje 8 karaktera.';
    }

    if (field === 'currentPassword' && value.length > 128) {
      return 'Trenutna lozinka može imati najviše 128 karaktera.';
    }

    if (field === 'newPassword' && value.length > 128) {
      return 'Nova lozinka može imati najviše 128 karaktera.';
    }

    if (field === 'newPassword' && value === this.passwordForm.currentPassword) {
      return 'Nova lozinka mora da se razlikuje od trenutne.';
    }

    if (field === 'confirmPassword' && value !== this.passwordForm.newPassword) {
      return 'Lozinke se ne poklapaju.';
    }

    return null;
  }

  changePassword(): void {
    this.passwordSubmitted = true;
    this.passwordError = null;
    this.passwordSuccess = null;

    if (
      this.passwordFieldError('currentPassword') ||
      this.passwordFieldError('newPassword') ||
      this.passwordFieldError('confirmPassword')
    ) {
      return;
    }

    this.isChangingPassword = true;
    this.profileService.changePassword(
      this.passwordForm.currentPassword,
      this.passwordForm.newPassword,
    ).subscribe({
      next: () => {
        this.passwordForm = {
          currentPassword: '',
          newPassword: '',
          confirmPassword: '',
        };
        this.passwordSubmitted = false;
        this.passwordSuccess = 'Lozinka je uspešno promenjena.';
        this.isChangingPassword = false;
        this.cdr.detectChanges();
      },
      error: err => {
        this.passwordError = apiErrorMessage(err, 'Greška pri promeni lozinke.');
        this.isChangingPassword = false;
        this.cdr.detectChanges();
      },
    });
  }

  openDeleteAccount(): void {
    this.isDeleteAccountOpen = true;
    this.deleteConfirmation = '';
    this.clearMessages();
  }

  cancelDeleteAccount(): void {
    this.isDeleteAccountOpen = false;
    this.deleteConfirmation = '';
    this.clearMessages();
  }

  expectedDeleteConfirmation(): string {
    return `${this.user()?.username ?? ''}-obrisi`;
  }

  canDeleteAccount(): boolean {
    return this.deleteConfirmation.trim() === this.expectedDeleteConfirmation();
  }

  deleteAccount(): void {
    const user = this.user();

    if (!user || !this.canDeleteAccount()) {
      this.errorMessage = `Unesi tačnu potvrdu: ${this.expectedDeleteConfirmation()}`;
      return;
    }

    this.isDeletingAccount = true;
    this.clearMessages();

    this.profileService.deleteAccount(user.id, this.deleteConfirmation.trim()).subscribe({
      next: () => {
        this.authService.clearSession();
        this.router.navigate(['/auth/login']);
      },
      error: err => {
        console.error('Account delete error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri brisanju naloga.');
        this.isDeletingAccount = false;
        this.cdr.detectChanges();
      },
    });
  }

  private loadTrainerProfile(): void {
    this.isLoadingTrainerProfile = true;

    this.trainingService.getMyTrainerProfile().subscribe({
      next: profile => {
        this.trainerProfile = profile;
        this.trainerForm = {
          bio: profile.bio ?? '',
          specializationsText: profile.specializations.join(', '),
          certificationsText: profile.certifications.join(', '),
        };
        if (this.route.snapshot.queryParamMap.get('editTrainer') === 'true') {
          this.startTrainerProfileEdit();
        }
        this.isLoadingTrainerProfile = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Trainer profile load error:', err);
        this.errorMessage = apiErrorMessage(err, 'Trenerski profil nije pronađen.');
        this.isLoadingTrainerProfile = false;
        this.cdr.detectChanges();
      },
    });
  }

  private updateCurrentUser(user: User): void {
    this.authService.updateCurrentUser(user);
  }

  private clearMessages(): void {
    this.errorMessage = null;
    this.successMessage = null;
  }

  private parseList(value: string): string[] {
    return value
      .split(',')
      .map(item => item.trim())
      .filter(Boolean);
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

