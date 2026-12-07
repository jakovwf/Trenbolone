import { Component, OnChanges, SimpleChanges, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { User } from '../../../../core/auth/models/user.model';
import { ProfileFormValue } from '../../models/profile-form.model';
import {
  formatSerbianMobileInput,
  isValidSerbianMobile,
  toSerbianPhoneNumber,
} from '../../../../shared/utils/serbian-phone.util';

@Component({
  selector: 'app-profile-edit-form',
  imports: [FormsModule],
  templateUrl: './profile-edit-form.html',
  styleUrl: './profile-edit-form.css',
})
export class ProfileEditForm implements OnChanges {
  user = input.required<User>();
  isSaving = input(false);
  save = output<ProfileFormValue>();
  cancel = output<void>();

  form: ProfileFormValue = {
    first_name: '',
    last_name: '',
    phonenumber: '',
    grad: '',
    ulica: '',
    kucni_broj: '',
  };

  errors: Partial<Record<keyof ProfileFormValue, string>> = {};

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['user']) {
      const user = this.user();
      const parsed = this.parseAdresa(user.adresa);
      this.form = {
        first_name: user.first_name,
        last_name: user.last_name,
        phonenumber: formatSerbianMobileInput(user.phonenumber),
        grad: parsed.grad,
        ulica: parsed.ulica,
        kucni_broj: parsed.kucni_broj,
      };
    }
  }

  submit(): void {
    if (!this.validate()) return;
    this.save.emit({
      ...this.form,
      phonenumber: toSerbianPhoneNumber(this.form.phonenumber)!,
    });
  }

  onPhoneInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const formatted = formatSerbianMobileInput(input.value);
    input.value = formatted;
    this.form.phonenumber = formatted;
    delete this.errors['phonenumber'];
  }

  private validate(): boolean {
    this.errors = {};
    if (!this.form.first_name.trim()) this.errors['first_name'] = 'Ime je obavezno.';
    if (!this.form.last_name.trim()) this.errors['last_name'] = 'Prezime je obavezno.';
    if (!this.form.phonenumber.trim()) {
      this.errors['phonenumber'] = 'Telefon je obavezan.';
    } else if (!isValidSerbianMobile(this.form.phonenumber)) {
      this.errors['phonenumber'] = 'Unesite broj u formatu 6X XXX XXX ili 6X XXX XXXX.';
    }
    if (this.form.grad.trim() && !this.form.ulica.trim()) this.errors['ulica'] = 'Ulica je obavezna ako je unet grad.';
    if (this.form.ulica.trim() && !this.form.grad.trim()) this.errors['grad'] = 'Grad je obavezan ako je uneta ulica.';
    return Object.keys(this.errors).length === 0;
  }

  private parseAdresa(adresa: string): { grad: string; ulica: string; kucni_broj: string } {
    if (!adresa) return { grad: '', ulica: '', kucni_broj: '' };
    const parts = adresa.split(',').map(p => p.trim());
    return {
      grad: parts[0] ?? '',
      ulica: parts[1] ?? '',
      kucni_broj: parts[2] ?? '',
    };
  }
}
