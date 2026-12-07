import { CommonModule } from '@angular/common';
import { Component, HostListener } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { QRCodeComponent } from 'angularx-qrcode';
import { UserDashboardFacade } from './user-dashboard.facade';

@Component({ selector: 'app-user-dashboard', imports: [CommonModule, FormsModule, QRCodeComponent, RouterLink], templateUrl: './dashboard.html', styleUrl: './dashboard.css' })
export class UserDashboard extends UserDashboardFacade {
  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.showQr) {
      this.closeQrCode();
    }
  }
}
