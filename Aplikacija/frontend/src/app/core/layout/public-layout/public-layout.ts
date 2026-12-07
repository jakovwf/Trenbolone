import { Component, HostListener, inject } from '@angular/core';
import { RouterLink, RouterOutlet, RouterLinkActive } from "@angular/router";
import { AuthService } from '../../auth/auth-service';
import { ToastContainer } from '../../../shared/components/toast-container/toast-container';

@Component({
  selector: 'app-public-layout',
  imports: [RouterLink, RouterOutlet, RouterLinkActive, ToastContainer],
  templateUrl: './public-layout.html',
  styleUrl: './public-layout.css',
})
export class PublicLayout {
  
  private readonly authService = inject(AuthService);

  mobileMenuOpen = false;
  mobileMenuClosing = false;
  isDesktop = window.innerWidth >= 992;
  headerHidden = false;
  private lastScrollY = window.scrollY;
  private readonly scrollThreshold = 8;
  private closeMenuTimeout?: ReturnType<typeof setTimeout>;

  toggleMenu(): void {
    if (this.mobileMenuClosing) {
      this.clearCloseMenuTimeout();
      this.mobileMenuClosing = false;
      this.mobileMenuOpen = true;
      this.headerHidden = false;
      return;
    }

    if (this.mobileMenuOpen) {
      this.closeMenu();
      return;
    }

    this.clearCloseMenuTimeout();
    this.mobileMenuOpen = true;
    this.mobileMenuClosing = false;
    this.headerHidden = false;
  }

  closeMenu(): void {
    if (!this.mobileMenuOpen || this.mobileMenuClosing) {
      return;
    }

    this.mobileMenuOpen = false;
    this.mobileMenuClosing = true;
    this.clearCloseMenuTimeout();
    this.closeMenuTimeout = setTimeout(() => {
      this.mobileMenuClosing = false;
    }, 180);
  }

  isLoggedIn(){
    return this.authService.isLoggedIn()
  }
  getDashboardUrl(){
    return this.authService.getDashboardUrl();
  }

  @HostListener('window:resize')
  onResize(): void {
    this.isDesktop = window.innerWidth >= 992;

    if (this.isDesktop) {
      this.clearCloseMenuTimeout();
      this.mobileMenuOpen = false;
      this.mobileMenuClosing = false;
    }
  }

  @HostListener('window:scroll')
  onScroll(): void {
    const currentScrollY = window.scrollY;
    const scrollDifference = currentScrollY - this.lastScrollY;

    if (currentScrollY <= 0) {
      this.headerHidden = false;
      this.lastScrollY = currentScrollY;
      return;
    }

    if (Math.abs(scrollDifference) < this.scrollThreshold) {
      return;
    }

    this.headerHidden = scrollDifference > 0 && currentScrollY > 72 && !this.mobileMenuOpen;
    this.lastScrollY = currentScrollY;
  }

  private clearCloseMenuTimeout(): void {
    if (this.closeMenuTimeout) {
      clearTimeout(this.closeMenuTimeout);
      this.closeMenuTimeout = undefined;
    }
  }
  isKorisnik(): boolean {
  return this.authService.currentUser()?.type === 'Korisnik';
}
logout() {
  this.authService.logout().subscribe({
    next: () => window.location.href = '/auth/login'
  });
}
}
