import { Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterOutlet, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../auth/auth-service';
import { DashboardNavItem } from './dashboard-nav-item.model';
import { filter } from 'rxjs';
import { ConfirmationDialog } from '../../../shared/components/confirmation-dialog/confirmation-dialog';

@Component({
  selector: 'app-dashboard-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ConfirmationDialog],
  templateUrl: './dashboard-layout.html',
  styleUrl: './dashboard-layout.css',
})

export class DashboardLayout {

    authService = inject(AuthService);
    router = inject(Router);
    route = inject(ActivatedRoute);
    pageTitle = signal('početna');

    constructor() {
      this.updatePageTitle();

      this.router.events
        .pipe(filter(event => event instanceof NavigationEnd))
        .subscribe(() => this.updatePageTitle());
    }

    clickLogout(){
      this.authService.logout().subscribe({
        next: () => this.router.navigate(['/auth/login'])
      })
    }

    navItems: DashboardNavItem[] = [
    {
      label: 'Početna',
      route: '/app/dashboard',
      icon: 'bi bi-speedometer2',
      roles: ['Korisnik'],
    },
    {
      label: 'Nalog',
      route: '/app/account',
      icon: 'bi bi-person',
      roles: ['Korisnik'],
    },
    {
      label: 'Treninzi',
      route: '/app/trainings',
      icon: 'bi bi-calendar-check',
      roles: ['Korisnik'],
    },
    {
      label: 'Moje porudžbine',
      route: '/app/orders',
      icon: 'bi bi-receipt',
      roles: ['Korisnik'],
    },

    {
      label: 'Početna',
      route: '/trainer/dashboard',
      icon: 'bi bi-speedometer2',
      roles: ['Trener'],
    },
    {
      label: 'Nalog',
      route: '/trainer/account',
      icon: 'bi bi-person',
      roles: ['Trener'],
    },
    {
      label: 'Radno vreme',
      route: '/trainer/availability',
      icon: 'bi bi-calendar-plus',
      roles: ['Trener'],
    },
    {
      label: 'Zakazani treninzi',
      route: '/trainer/appointments',
      icon: 'bi bi-calendar-week',
      roles: ['Trener'],
    },

    {
      label: 'Početna',
      route: '/staff/dashboard',
      icon: 'bi bi-speedometer2',
      roles: ['Radnik'],
    },
    {
      label: 'Nalog',
      route: '/staff/account',
      icon: 'bi bi-person',
      roles: ['Radnik'],
    },
    {
      label: 'Skeniranje QR koda',
      route: '/staff/scan',
      icon: 'bi bi-qr-code-scan',
      roles: ['Radnik'],
    },
    {
      label: 'Porudžbine',
      route: '/staff/orders',
      icon: 'bi bi-receipt',
      roles: ['Radnik'],
    },
    {
      label: 'Kvarovi',
      route: '/staff/faults',
      icon: 'bi bi-exclamation-diamond',
      roles: ['Radnik'],
    },

    {
      label: 'Administracija',
      route: '/admin/dashboard',
      icon: 'bi bi-person-gear',
      roles: ['Admin'],
    },
    {
      label: 'Nalog',
      route: '/admin/account',
      icon: 'bi bi-person',
      roles: ['Admin'],
    },
    {
      label: 'Web prodavnica',
      route: '/shop',
      icon: 'bi bi-bag',
      roles: ['Korisnik'],
    },
    {
    label: 'Skeniranje QR koda',
    route: '/admin/scan',
    icon: 'bi bi-qr-code-scan',
    roles: ['Admin'],
    },
    {
      label: 'Statistika',
      route: '/admin/statistic',
      icon: 'bi bi-graph-up',
      roles: ['Admin'],
    },
    {
      label: 'Kvarovi',
      route: '/admin/faults',
      icon: 'bi bi-exclamation-diamond',
      roles: ['Admin'],
    },
    {
      label: 'Porudžbine',
      route: '/admin/orders',
      icon: 'bi bi-receipt',
      roles: ['Admin'],
    },
    {
      label: 'Proizvodi',
      route: '/admin/products',
      icon: 'bi bi-box-seam',
      roles: ['Admin'],
    },
    {
      label: 'Članarine',
      route: '/admin/memberships',
      icon: 'bi bi-card-checklist',
      roles: ['Admin'],
    },
    {
      label: 'Teretana',
      route: '/admin/gym-settings',
      icon: 'bi bi-building-gear',
      roles: ['Admin'],
    },
    {
      label: 'Treneri',
      route: '/admin/trainer-requests',
      icon: 'bi bi-person-badge',
      roles: ['Admin'],
    },
    {
      label: 'Radnici',
      route: '/admin/workers',
      icon: 'bi bi-people-fill',
      roles: ['Admin'],
    },
  ];


  visibleNavItems = computed(() => {
    const role = this.authService.currentUser()?.type;

    if (!role) {
      return [];
    }

    return this.navItems.filter(item => item.roles.includes(role));
  });

  isAdmin = computed(() => this.authService.currentUser()?.type === 'Admin');

 private updatePageTitle() {
  let activeRoute: ActivatedRoute | undefined = this.route;

  while (activeRoute?.firstChild) {
    activeRoute = activeRoute.firstChild;
  }

  const routeTitle = activeRoute?.snapshot?.title;

  this.pageTitle.set(routeTitle ? String(routeTitle) : 'Početna');
}

}
