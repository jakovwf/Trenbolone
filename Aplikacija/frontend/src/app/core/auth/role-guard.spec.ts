import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, provideRouter } from '@angular/router';
import { signal } from '@angular/core';
import { AuthService } from './auth-service';
import { roleGuard } from './role-guard';
import { User } from './models/user.model';

describe('roleGuard', () => {
  let router: Router;
  let currentUser: ReturnType<typeof signal<User | null>>;
  let loggedIn = false;

  const user: User = {
    id: 1,
    username: 'ana',
    email: 'ana@example.com',
    first_name: 'Ana',
    last_name: 'Anic',
    phonenumber: '+38160111222',
    adresa: 'Test 1',
    type: 'Korisnik',
    is_active: true,
    created_at: '2026-01-01T00:00:00',
  };

  beforeEach(() => {
    currentUser = signal<User | null>(null);
    loggedIn = false;

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            isLoggedIn: () => loggedIn,
            currentUser,
            getDashboardUrl: () => currentUser()?.type === 'Admin' ? '/admin/dashboard' : '/app/dashboard',
          },
        },
      ],
    });

    router = TestBed.inject(Router);
  });

  function runGuard(data: Record<string, unknown>) {
    const route = { data } as ActivatedRouteSnapshot;
    const state = { url: '/app/dashboard' } as RouterStateSnapshot;
    return TestBed.runInInjectionContext(() => roleGuard(route, state));
  }

  it('allows guests to open guest-only routes', () => {
    expect(runGuard({ isGuest: true })).toBe(true);
  });

  it('redirects logged-in users away from guest-only routes', () => {
    loggedIn = true;
    currentUser.set(user);

    const result = runGuard({ isGuest: true });

    expect(router.serializeUrl(result as ReturnType<Router['createUrlTree']>)).toBe('/app/dashboard');
  });

  it('redirects anonymous users to login for protected routes', () => {
    const result = runGuard({ roles: ['Korisnik'] });

    expect(router.serializeUrl(result as ReturnType<Router['createUrlTree']>)).toBe(
      '/auth/login?returnUrl=%2Fapp%2Fdashboard'
    );
  });

  it('allows access when logged-in user has expected role', () => {
    loggedIn = true;
    currentUser.set(user);

    expect(runGuard({ roles: ['Korisnik'] })).toBe(true);
  });

  it('redirects logged-in user with wrong role to their dashboard', () => {
    loggedIn = true;
    currentUser.set(user);

    const result = runGuard({ roles: ['Admin'] });

    expect(router.serializeUrl(result as ReturnType<Router['createUrlTree']>)).toBe('/app/dashboard');
  });
});

