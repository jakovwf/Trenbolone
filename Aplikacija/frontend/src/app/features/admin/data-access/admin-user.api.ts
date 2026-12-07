import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { AuthResponse } from '../../../core/auth/models/auth.models';
import { User, UserRole } from '../../../core/auth/models/user.model';
import { environment } from '../../../../environments/environment';

export interface WorkerFormValue {
  username: string;
  email: string;
  password: string;
  first_name: string;
  last_name: string;
  phonenumber: string;
  adresa: string;
  type: UserRole;
}

interface UpdateWorkerRequest {
  username: string;
  email: string;
  newPassword: string | null;
  firstName: string;
  lastName: string;
  phoneNumber: string;
  address: string;
}

@Injectable({ providedIn: 'root' })
export class AdminUserService {
  private readonly userBase = `${environment.apiUrl}/User`;
  private readonly authBase = `${environment.apiUrl}/Auth`;

  constructor(private http: HttpClient) {}

  getAll(): Observable<User[]> {
    return this.http.get<User[]>(this.userBase);
  }

  createWorker(value: WorkerFormValue): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.authBase}/register-worker`, {
      ...value,

    });
  }

  updateWorker(id: number, value: WorkerFormValue): Observable<User> {
    const request: UpdateWorkerRequest = {
      username: value.username,
      email: value.email,
      newPassword: value.password.trim() || null,
      firstName: value.first_name,
      lastName: value.last_name,
      phoneNumber: value.phonenumber,
      address: value.adresa,
    };

    return this.http.put<User>(`${this.userBase}/workers/${id}`, request);
  }

  deleteUser(id: number, confirmation: string): Observable<void> {
    return this.http.delete<void>(`${this.userBase}/${id}`, {
      body: { confirmation },
    });
  }
}
