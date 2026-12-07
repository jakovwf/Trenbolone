import { Component, inject, signal } from '@angular/core';
import { UiCard } from "../../../shared/components/ui-card/ui-card";
import { UiButton } from "../../../shared/components/ui-button/ui-button";
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth-service';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';

@Component({
  selector: 'app-login',
  imports: [UiCard, UiButton, RouterLink, FormsModule, AppAlert],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  private readonly as = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  emailOrUsername = '';
  password = '';

  errorMessage = signal('');
  isLoading = signal(false);

  authMessage = signal(this.getAuthMessage());

  onLogin() {
    if (this.isLoading()) {
      return;
    }

    if (this.emailOrUsername === '' || this.password === '') {
      this.errorMessage.set('Unesite sve podatke.');
      return;
    }

    this.errorMessage.set('');
    this.isLoading.set(true);

    this.as.login(this.emailOrUsername, this.password).subscribe({
      next: () => {
        this.router.navigateByUrl(this.getRedirectUrl());
      },
      error: () => {
        this.isLoading.set(false);
        this.errorMessage.set('Podaci nisu ispravni.');
      },
    });
  }

  private getRedirectUrl(): string {
    return this.route.snapshot.queryParamMap.get('returnUrl')
      ?? this.as.getDashboardUrl();
  }

  private getAuthMessage(): string {
    const source = this.route.snapshot.queryParamMap.get('from');

    if (source === 'cart') {
      return 'Da biste nastavili kupovinu, morate se prijaviti ili registrovati.';
    }

    if (source === 'training') {
      return 'Da biste zakazali trening, morate se prijaviti ili registrovati.';
    }

    return '';
  }
}
