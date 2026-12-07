import { DOCUMENT } from '@angular/common';
import { ChangeDetectorRef, Injectable, inject, signal, OnDestroy, OnInit } from '@angular/core';
import { AuthService } from '../../../core/auth/auth-service';
import { User } from '../../../core/auth/models/user.model';
import { catchError, finalize, map, of, tap, timeout } from 'rxjs';
import { GymAccessLog } from '../../gym/data-access/gym-stats.api';
import { apiErrorMessage } from '../../../core/http/api-error.util';
import { TrainerRequest, TrainerRequestService } from '../../training/data-access/trainer-request.api';
import { ProfileService } from '../../profile/data-access/profile.api';


@Injectable()
export class UserDashboardFacade implements OnInit, OnDestroy {
  private readonly _authService = inject(AuthService);
  private readonly trainerRequestService = inject(TrainerRequestService);
  private readonly profileService = inject(ProfileService);
  private readonly gymAccessLog = inject(GymAccessLog);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly document = inject(DOCUMENT);
  private previousBodyOverflow: string | null = null;


  readonly user = signal<User | null>(this._authService.currentUser());
  trainerRequest = signal<TrainerRequest | null>(null);
  showTrainerRequestForm = false;
  trainerRequestForm = {
    bio: '',
    specializationsText: '',
    certificationsText: '',
    message: '',
  };
  isRequestLoading = false;
  isRequestSaving = false;
  requestError: string | null = null;
  requestSuccess: string | null = null;
  currentUsersInGym: number | null = null;
  isCurrentUsersLoading = false;
  currentUsersError: string | null = null;
  isRegeneratingQrCode = false;
  qrCodeError: string | null = null;
  qrCodeSuccess: string | null = null;
  readonly GYM_CAPACITY = 50;
  showQr = false;

  getGymOccupancyPercent(): number {
    if (this.currentUsersInGym === null) return 0;
    return Math.min(Math.round((this.currentUsersInGym / this.GYM_CAPACITY) * 100), 100);
  }

  ngOnInit(): void {
    this.loadCurrentUsersInGym();
    this.loadTrainerRequest();
  }

  ngOnDestroy(): void {
    this.restoreBodyScroll();
  }

  isRegularUser(): boolean {
    return this.user()?.type === 'Korisnik';
  }

  showQrCode(): void {
    if (this.isRegeneratingQrCode || !this.user()?.userMembership) {
      return;
    }

    this.isRegeneratingQrCode = true;
    this.qrCodeError = null;
    this.qrCodeSuccess = null;

    this.profileService.regenerateQrCode().subscribe({
      next: updatedUser => {
        this._authService.updateCurrentUser(updatedUser);
        this.user.set(updatedUser);
        this.qrCodeSuccess = null;
        this.isRegeneratingQrCode = false;
        this.showQr = true;
        this.previousBodyOverflow = this.document.body.style.overflow;
        this.document.body.style.overflow = 'hidden';
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('QR code regeneration error:', err);
        this.qrCodeError = apiErrorMessage(err, 'Greška pri regenerisanju QR koda.');
        this.isRegeneratingQrCode = false;
        this.cdr.detectChanges();
      },
    });
  }

  closeQrCode(): void {
    this.showQr = false;
    this.restoreBodyScroll();
  }

  private restoreBodyScroll(): void {
    if (this.previousBodyOverflow !== null) {
      this.document.body.style.overflow = this.previousBodyOverflow;
      this.previousBodyOverflow = null;
    }
  }

  loadCurrentUsersInGym(): void {
    this.isCurrentUsersLoading = true;
    this.currentUsersError = null;
    this.currentUsersInGym = null;
    this.cdr.detectChanges();

    console.debug('Loading current users in gym...');

    this.gymAccessLog.getCurrentUsers().pipe(
      timeout(10000),
      tap(response => console.debug('Current users response:', response)),
      map(response => {
        if (!response || typeof response.currentUsers !== 'number') {
          throw new Error('Unexpected current users response.');
        }

        return response.currentUsers;
      }),
      catchError(err => {
        console.error('Current users load error:', err);
        this.currentUsersError = 'Nije moguće učitati broj korisnika.';
        return of(null);
      }),
      finalize(() => {
        this.isCurrentUsersLoading = false;
        console.debug('Current users loading finished:', this.isCurrentUsersLoading);
        this.cdr.detectChanges();
      })
    ).subscribe({
      next: currentUsers => {
        if (currentUsers === null) {
          return;
        }

        this.currentUsersInGym = currentUsers;
        this.currentUsersError = null;
        this.cdr.detectChanges();
      },
    });
  }

  loadTrainerRequest(): void {
    if (this.user()?.type !== 'Korisnik') return;

    this.isRequestLoading = true;
    this.trainerRequestService.getMine().subscribe({
      next: request => {
        this.trainerRequest.set(request);
        this.isRequestLoading = false;
      },
      error: err => {
        console.error('Trainer request status error:', err);
        this.requestError = 'Greška pri učitavanju statusa zahteva.';
        this.isRequestLoading = false;
      },
    });
  }

  submitTrainerRequest(): void {
    if (this.trainerRequestForm.bio.trim().length < 20) {
      this.requestError = 'Bio mora imati najmanje 20 karaktera.';
      return;
    }

    this.isRequestSaving = true;
    this.requestError = null;
    this.requestSuccess = null;

    this.trainerRequestService.create({
      bio: this.trainerRequestForm.bio.trim(),
      specializations: this.parseList(this.trainerRequestForm.specializationsText),
      certifications: this.parseList(this.trainerRequestForm.certificationsText),
      message: this.trainerRequestForm.message.trim() || undefined,
    }).subscribe({
      next: request => {
        this.trainerRequest.set(request);
        this.showTrainerRequestForm = false;
        this.trainerRequestForm = {
          bio: '',
          specializationsText: '',
          certificationsText: '',
          message: '',
        };
        this.requestSuccess = 'Zahtev je poslat adminu.';
        this.isRequestSaving = false;
      },
      error: err => {
        console.error('Trainer request create error:', err);
        this.requestError = 'Zahtev nije poslat. Mozda vec postoji zahtev koji ceka odobrenje.';
        this.isRequestSaving = false;
      },
    });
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

