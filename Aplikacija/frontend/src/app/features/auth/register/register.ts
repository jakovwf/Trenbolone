import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { UiButton } from '../../../shared/components/ui-button/ui-button';
import { UiCard } from '../../../shared/components/ui-card/ui-card';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { UserCreate } from '../../../core/auth/models/user-create.model';
import { AuthService } from '../../../core/auth/auth-service';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import {
  formatSerbianMobileInput,
  toSerbianPhoneNumber,
} from '../../../shared/utils/serbian-phone.util';

type RegisterControlName =
  | 'username'
  | 'email'
  | 'password'
  | 'confirmPassword'
  | 'firstName'
  | 'lastName'
  | 'phoneNumber';

type ServerValidationErrors = Record<string, string[]>;

const usernamePattern = /^[a-zA-Z0-9._-]+$/;
const phoneNumberPattern = /^6\d \d{3} \d{3,4}$/;

const backendFieldMap: Record<string, RegisterControlName> = {
  username: 'username',
  email: 'email',
  password: 'password',
  first_name: 'firstName',
  last_name: 'lastName',
  phonenumber: 'phoneNumber',
};

@Component({
  selector: 'app-register',
  imports: [UiCard, UiButton, RouterLink, ReactiveFormsModule, AppAlert],
  templateUrl: './register.html',
  styleUrl: './register.css',
})
export class Register {
  private readonly fb = inject(FormBuilder);
  private readonly as = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  registerError = signal('');
  serverErrors = signal<Partial<Record<RegisterControlName, string[]>>>({});
  isLoading = signal(false);

  authMessage = signal(this.getAuthMessage());

  form = this.fb.group({
    username: ['', [
      Validators.required,
      Validators.minLength(3),
      Validators.maxLength(32),
      Validators.pattern(usernamePattern),
    ]],
    email: ['', [
      Validators.required,
      Validators.email,
      Validators.maxLength(254),
    ]],
    password: ['', [
      Validators.required,
      Validators.minLength(8),
      Validators.maxLength(128),
    ]],
    confirmPassword: ['', [Validators.required]],
    firstName: ['', [
      Validators.required,
      Validators.minLength(2),
      Validators.maxLength(80),
    ]],
    lastName: ['', [
      Validators.required,
      Validators.minLength(2),
      Validators.maxLength(80),
    ]],
    phoneNumber: ['', [
      Validators.required,
      Validators.maxLength(32),
      Validators.pattern(phoneNumberPattern),
    ]],
  });

  constructor() {
    for (const controlName of Object.keys(this.form.controls) as RegisterControlName[]) {
      this.form.controls[controlName].valueChanges.subscribe(() => {
        this.clearServerError(controlName);
      });
    }
  }

  showError(controlName: RegisterControlName) {
    const control = this.form.controls[controlName];
    return (control.invalid && control.touched) || !!this.serverErrors()[controlName]?.length;
  }

  getErrorMessage(controlName: RegisterControlName) {
    const serverError = this.serverErrors()[controlName]?.[0];
    if (serverError) {
      return serverError;
    }

    const control = this.form.controls[controlName];
    const errors = control.errors;
    if (!errors) {
      return '';
    }

    if (errors['required']) {
      return this.requiredMessage(controlName);
    }
    if (errors['email']) {
      return 'Unesite ispravnu email adresu.';
    }
    if (errors['minlength']) {
      return this.minLengthMessage(controlName, errors['minlength'].requiredLength);
    }
    if (errors['maxlength']) {
      return this.maxLengthMessage(controlName, errors['maxlength'].requiredLength);
    }
    if (errors['pattern']) {
      return this.patternMessage(controlName);
    }

    return 'Vrijednost nije ispravna.';
  }

  passwordsDontMatch(): boolean {
    const password = this.form.controls.password.value;
    const confirmPassword = this.form.controls.confirmPassword.value;
    return !!confirmPassword && password !== confirmPassword && this.form.controls.confirmPassword.touched;
  }

  onPhoneInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const formatted = formatSerbianMobileInput(input.value);
    input.value = formatted;
    this.form.controls.phoneNumber.setValue(formatted);
  }

  onRegister() {
    if (this.isLoading()) {
      return;
    }

    this.registerError.set('');
    this.serverErrors.set({});

    if (this.passwordsDontMatch()) {
      this.form.markAllAsTouched();
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const formValue = this.form.getRawValue();
    const phoneNumber = toSerbianPhoneNumber(formValue.phoneNumber);
    if (!phoneNumber) {
      this.form.controls.phoneNumber.setErrors({ pattern: true });
      this.form.controls.phoneNumber.markAsTouched();
      return;
    }

    const newUser: UserCreate = {
      username: formValue.username!,
      email: formValue.email!,
      password: formValue.password!,
      type: 'Korisnik',
      first_name: formValue.firstName!,
      last_name: formValue.lastName!,
      phonenumber: phoneNumber,
      adresa: '',
    };

    this.isLoading.set(true);

    this.as.register(newUser).subscribe({
      next: () => {
        this.router.navigateByUrl(this.getRedirectUrl());
      },
      error: error => {
        this.isLoading.set(false);
        console.error('Registracija nije uspela.', error);
        this.handleRegisterError(error);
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

  private handleRegisterError(error: unknown) {
    const body = this.getErrorBody(error);

    if (body && typeof body !== 'string') {
      if (body.errors) {
        this.applyServerErrors(body.errors);
        return;
      }

      if (body.detail) {
        this.registerError.set(body.detail);
        return;
      }
    }

    if (typeof body === 'string') {
      this.registerError.set(body);
      return;
    }

    this.registerError.set('Registracija nije uspela. Proverite podatke i pokušajte ponovo.');
  }

  private getErrorBody(error: unknown): { errors?: ServerValidationErrors; detail?: string } | string | null {
    if (!error || typeof error !== 'object' || !('error' in error)) {
      return null;
    }

    const body = (error as { error: unknown }).error;
    if (typeof body === 'string') {
      return body;
    }

    if (body && typeof body === 'object') {
      return body as { errors?: ServerValidationErrors; detail?: string };
    }

    return null;
  }

  private applyServerErrors(errors: ServerValidationErrors) {
    const nextErrors: Partial<Record<RegisterControlName, string[]>> = {};
    const generalErrors: string[] = [];

    for (const [backendField, messages] of Object.entries(errors)) {
      const controlName = backendFieldMap[backendField];
      if (controlName) {
        nextErrors[controlName] = messages.map((message) => this.translateServerError(message));
      } else {
        generalErrors.push(...messages.map((message) => this.translateServerError(message)));
      }
    }

    this.serverErrors.set(nextErrors);
    this.registerError.set(generalErrors[0] ?? '');
    this.form.markAllAsTouched();
  }

  private clearServerError(controlName: RegisterControlName) {
    const currentErrors = this.serverErrors();
    if (!currentErrors[controlName]) {
      return;
    }

    const { [controlName]: _removed, ...remainingErrors } = currentErrors;
    this.serverErrors.set(remainingErrors);
  }

  private translateServerError(message: string) {
    const translations: Record<string, string> = {
      'Username may contain only letters, numbers, dot, underscore and dash.':
        'Korisničko ime moze sadrzati samo slova, brojeve, tacku, donju crtu i crticu.',
      'Phone number format is invalid.':
        'Format broja telefona nije ispravan.',
    };

    return translations[message] ?? message;
  }

  private requiredMessage(controlName: RegisterControlName) {
    const messages: Record<RegisterControlName, string> = {
      username: 'Korisničko ime je obavezno.',
      email: 'Email je obavezan.',
      password: 'Lozinka je obavezna.',
      confirmPassword: 'Potvrdite lozinku.',
      firstName: 'Ime je obavezno.',
      lastName: 'Prezime je obavezno.',
      phoneNumber: 'Broj telefona je obavezan.',
    };

    return messages[controlName];
  }

  private minLengthMessage(controlName: RegisterControlName, length: number) {
    const messages: Partial<Record<RegisterControlName, string>> = {
      username: `Korisničko ime mora imati najmanje ${length} karaktera.`,
      password: `Lozinka mora imati najmanje ${length} karaktera.`,
      firstName: `Ime mora imati najmanje ${length} karaktera.`,
      lastName: `Prezime mora imati najmanje ${length} karaktera.`,
    };

    return messages[controlName] ?? `Polje mora imati najmanje ${length} karaktera.`;
  }

  private maxLengthMessage(controlName: RegisterControlName, length: number) {
    const messages: Partial<Record<RegisterControlName, string>> = {
      username: `Korisničko ime moze imati najvise ${length} karaktera.`,
      email: `Email moze imati najvise ${length} karaktera.`,
      password: `Lozinka moze imati najvise ${length} karaktera.`,
      firstName: `Ime moze imati najvise ${length} karaktera.`,
      lastName: `Prezime moze imati najvise ${length} karaktera.`,
      phoneNumber: `Broj telefona moze imati najvise ${length} karaktera.`,
    };

    return messages[controlName] ?? `Polje moze imati najvise ${length} karaktera.`;
  }

  private patternMessage(controlName: RegisterControlName) {
    const messages: Partial<Record<RegisterControlName, string>> = {
      username: 'Korisničko ime moze sadrzati samo slova, brojeve, tacku, donju crtu i crticu.',
      phoneNumber: 'Format broja telefona nije ispravan.',
    };

    return messages[controlName] ?? 'Vrijednost nije u ispravnom formatu.';
  }
}
