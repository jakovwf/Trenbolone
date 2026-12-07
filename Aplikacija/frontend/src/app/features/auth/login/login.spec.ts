import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../../core/auth/auth-service';
import { AuthResponse } from '../../../core/auth/models/auth.models';
import { User } from '../../../core/auth/models/user.model';
import { Login } from './login';

describe('Login', () => {
  let component: Login;
  let fixture: ComponentFixture<Login>;
  let authService: {
    login: ReturnType<typeof vi.fn>;
    getDashboardUrl: ReturnType<typeof vi.fn>;
  };
  let router: Router;
  let routeParams: Record<string, string>;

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

  beforeEach(async () => {
    authService = {
      login: vi.fn(),
      getDashboardUrl: vi.fn(() => '/app/dashboard'),
    };
    routeParams = {};

    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              queryParamMap: {
                get: (key: string) => routeParams[key] ?? null,
              },
            },
          },
        },
        { provide: AuthService, useValue: authService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    fixture.detectChanges();
  });

  it('creates the login component', () => {
    expect(component).toBeTruthy();
  });

  it('does not call auth service when required fields are empty', () => {
    component.onLogin();

    expect(component.errorMessage()).toBe('Unesite sve podatke.');
    expect(authService.login).not.toHaveBeenCalled();
  });

  it('calls auth service and navigates to dashboard after successful login', () => {
    const response: AuthResponse = { accessToken: 'token', user };
    authService.login.mockReturnValue(of(response));
    component.emailOrUsername = 'ana';
    component.password = 'secret';

    component.onLogin();

    expect(component.isLoading()).toBe(true);
    expect(authService.login).toHaveBeenCalledWith('ana', 'secret');
    expect(authService.getDashboardUrl).toHaveBeenCalled();
    expect(router.navigateByUrl).toHaveBeenCalledWith('/app/dashboard');
  });

  it('navigates back to checkout when login was opened from cart', () => {
    const response: AuthResponse = { accessToken: 'token', user };
    authService.login.mockReturnValue(of(response));
    routeParams = { returnUrl: '/cart/delivery', from: 'cart' };

    component.emailOrUsername = 'ana';
    component.password = 'secret';

    component.onLogin();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/cart/delivery');
  });

  it('shows error and re-enables submit after failed login', () => {
    authService.login.mockReturnValue(throwError(() => new Error('bad credentials')));
    component.emailOrUsername = 'ana';
    component.password = 'wrong';

    component.onLogin();

    expect(component.isLoading()).toBe(false);
    expect(component.errorMessage()).toBe('Podaci nisu ispravni.');
  });

  it('ignores repeated submit while loading', () => {
    component.isLoading.set(true);
    component.emailOrUsername = 'ana';
    component.password = 'secret';

    component.onLogin();

    expect(authService.login).not.toHaveBeenCalled();
  });
});

