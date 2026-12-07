import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../../core/auth/auth-service';
import { AuthResponse } from '../../../core/auth/models/auth.models';
import { User } from '../../../core/auth/models/user.model';
import { Register } from './register';

describe('Register', () => {
  let component: Register;
  let fixture: ComponentFixture<Register>;
  let authService: {
    register: ReturnType<typeof vi.fn>;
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
    adresa: '',
    type: 'Korisnik',
    is_active: true,
    created_at: '2026-01-01T00:00:00',
  };

  beforeEach(async () => {
    authService = {
      register: vi.fn(),
      getDashboardUrl: vi.fn(() => '/app/dashboard'),
    };
    routeParams = {};

    await TestBed.configureTestingModule({
      imports: [Register],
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

    fixture = TestBed.createComponent(Register);
    component = fixture.componentInstance;
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    fixture.detectChanges();
  });

  it('creates the register component with invalid empty form', () => {
    expect(component).toBeTruthy();
    expect(component.form.invalid).toBe(true);
  });

  it('reports field validation messages', () => {
    const username = component.form.controls.username;
    username.setValue('a!');
    username.markAsTouched();

    expect(component.showError('username')).toBe(true);
    expect(component.getErrorMessage('username')).toBe('Korisničko ime mora imati najmanje 3 karaktera.');

    username.setValue('abc!');
    expect(component.getErrorMessage('username')).toBe(
      'Korisničko ime moze sadrzati samo slova, brojeve, tacku, donju crtu i crticu.'
    );
  });

  it('does not submit invalid form', () => {
    component.onRegister();

    expect(authService.register).not.toHaveBeenCalled();
    expect(component.form.touched).toBe(true);
  });

  it('does not submit when passwords do not match', () => {
    fillValidForm();
    component.form.controls.confirmPassword.setValue('different');
    component.form.controls.confirmPassword.markAsTouched();

    component.onRegister();

    expect(component.passwordsDontMatch()).toBe(true);
    expect(authService.register).not.toHaveBeenCalled();
  });

  it('submits valid form with backend DTO field names and navigates', () => {
    const response: AuthResponse = { accessToken: 'token', user };
    authService.register.mockReturnValue(of(response));
    fillValidForm();

    component.onRegister();

    expect(component.isLoading()).toBe(true);
    expect(authService.register).toHaveBeenCalledWith({
      username: 'ana',
      email: 'ana@example.com',
      password: 'password123',
      type: 'Korisnik',
      first_name: 'Ana',
      last_name: 'Anic',
      phonenumber: '+381 60 111 2222',
      adresa: '',
    });
    expect(router.navigateByUrl).toHaveBeenCalledWith('/app/dashboard');
  });

  it('navigates back to checkout after registration when opened from cart', () => {
    const response: AuthResponse = { accessToken: 'token', user };
    authService.register.mockReturnValue(of(response));
    routeParams = { returnUrl: '/cart/delivery', from: 'cart' };
    fillValidForm();

    component.onRegister();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/cart/delivery');
  });

  it('maps backend validation errors to form controls', () => {
    authService.register.mockReturnValue(throwError(() => ({
      error: {
        errors: {
          username: ['Username may contain only letters, numbers, dot, underscore and dash.'],
          other: ['General failure'],
        },
      },
    })));
    fillValidForm();

    component.onRegister();

    expect(component.isLoading()).toBe(false);
    expect(component.serverErrors().username?.[0]).toBe(
      'Korisničko ime moze sadrzati samo slova, brojeve, tacku, donju crtu i crticu.'
    );
    expect(component.registerError()).toBe('General failure');
  });

  function fillValidForm() {
    component.form.setValue({
      username: 'ana',
      email: 'ana@example.com',
      password: 'password123',
      confirmPassword: 'password123',
      firstName: 'Ana',
      lastName: 'Anic',
      phoneNumber: '60 111 2222',
    });
  }
});

