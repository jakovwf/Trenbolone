import { Component, inject } from '@angular/core';
import { AuthService } from '../../../core/auth/auth-service';
import { DatePipe } from '@angular/common';
import { AccessQr } from '../../profile/components/access-qr/access-qr';
@Component({
  selector: 'app-worker-dashboard',
  imports: [DatePipe, AccessQr],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard {
  private readonly authService = inject(AuthService);
  readonly user = this.authService.currentUser;
}
