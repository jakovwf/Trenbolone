import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';
import { AuthResponse, RefreshResponse } from './models/auth.models';
import { UserCreate } from './models/user-create.model';
import { User } from './models/user.model';

@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);
  private readonly authUrl = `${environment.apiUrl}/Auth`;
  private readonly userUrl = `${environment.apiUrl}/User`;

  login(usernameOrEmail: string, password: string) {
    return this.http.post<AuthResponse>(`${this.authUrl}/login`, {
      usernameOrEmail,
      password,
    }, { withCredentials: true });
  }

  register(value: UserCreate) {
    return this.http.post<AuthResponse>(`${this.authUrl}/register`, value, {
      withCredentials: true,
    });
  }

  logout() {
    return this.http.post(`${this.authUrl}/logout`, {}, {
      withCredentials: true,
      responseType: 'text',
    });
  }

  refreshAccessToken() {
    return this.http.post<RefreshResponse>(`${this.authUrl}/refresh`, {}, {
      withCredentials: true,
    });
  }

  getUser(id: number) {
    return this.http.get<User>(`${this.userUrl}/${id}`);
  }
}
