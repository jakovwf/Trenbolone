import { DOCUMENT } from '@angular/common';
import { ChangeDetectorRef, Component, HostListener, OnDestroy, inject } from '@angular/core';
import { QRCodeComponent } from 'angularx-qrcode';
import { AuthService } from '../../../../core/auth/auth-service';
import { apiErrorMessage } from '../../../../core/http/api-error.util';
import { ProfileService } from '../../data-access/profile.api';

@Component({
  selector: 'app-access-qr',
  imports: [QRCodeComponent],
  templateUrl: './access-qr.html',
  styleUrl: './access-qr.css',
})
export class AccessQr implements OnDestroy {
  private readonly authService = inject(AuthService);
  private readonly profileService = inject(ProfileService);
  private readonly document = inject(DOCUMENT);
  private readonly cdr = inject(ChangeDetectorRef);
  private previousBodyOverflow: string | null = null;

  readonly user = this.authService.currentUser;
  isPreparing = false;
  errorMessage: string | null = null;
  showQr = false;

  showQrCode(): void {
    if (this.isPreparing) return;

    this.isPreparing = true;
    this.errorMessage = null;
    this.profileService.regenerateQrCode().subscribe({
      next: updatedUser => {
        this.authService.updateCurrentUser(updatedUser);
        this.isPreparing = false;
        this.showQr = true;
        this.previousBodyOverflow = this.document.body.style.overflow;
        this.document.body.style.overflow = 'hidden';
        this.cdr.detectChanges();
      },
      error: error => {
        this.errorMessage = apiErrorMessage(error, 'Greška pri pripremi QR koda.');
        this.isPreparing = false;
        this.cdr.detectChanges();
      },
    });
  }

  closeQrCode(): void {
    this.showQr = false;
    this.restoreBodyScroll();
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.showQr) this.closeQrCode();
  }

  ngOnDestroy(): void {
    this.restoreBodyScroll();
  }

  private restoreBodyScroll(): void {
    if (this.previousBodyOverflow === null) return;
    this.document.body.style.overflow = this.previousBodyOverflow;
    this.previousBodyOverflow = null;
  }
}
