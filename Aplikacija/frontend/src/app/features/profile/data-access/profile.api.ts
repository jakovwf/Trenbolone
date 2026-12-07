import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { User } from '../../../core/auth/models/user.model';
import { ProfileFormValue } from '../models/profile-form.model';
import { environment } from '../../../../environments/environment';
import { of, switchMap } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class ProfileService {
  private readonly http = inject(HttpClient);
  private readonly userBase = `${environment.apiUrl}/User`;

  updateProfile(user: User, value: ProfileFormValue) {
    const adresa = [value.grad, value.ulica, value.kucni_broj]
      .map(p => p.trim())
      .filter(Boolean)
      .join(', ');

    return this.http.put<User | null>(`${this.userBase}/${user.id}`, {
      username: user.username,
      email: user.email,
      password: 'unchanged',
      type: user.type,
      first_name: value.first_name,
      last_name: value.last_name,
      phonenumber: value.phonenumber,
      adresa,
    }).pipe(
      switchMap(updatedUser => updatedUser
        ? of(updatedUser)
        : this.http.get<User>(`${this.userBase}/${user.id}`))
    );
  }

  updateProfileImage(userId: number, image: File) {
    const formData = new FormData();
    formData.set('image', image);
    return this.http.put<User>(`${this.userBase}/${userId}/profile-image`, formData);
  }

  regenerateQrCode() {
    return this.http.post<User>(`${this.userBase}/qr-code/regenerate`, {});
  }

  changePassword(currentPassword: string, newPassword: string) {
    return this.http.put<void>(`${this.userBase}/me/password`, {
      currentPassword,
      newPassword,
    });
  }

  deleteAccount(userId: number, confirmation: string) {
    return this.http.delete<void>(`${this.userBase}/${userId}`, {
      body: { confirmation },
    });
  }
}
