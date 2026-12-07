import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

export interface TrainerRequest {
  id: number;
  userId: number;
  username: string;
  userFullName: string;
  email: string;
  phoneNumber: string;
  status: 'Pending' | 'Approved' | 'Rejected';
  bio: string;
  specializations: string[];
  certifications: string[];
  message?: string | null;
  adminNote?: string | null;
  reviewedById?: number | null;
  reviewedByFullName?: string | null;
  createdAt: string;
  reviewedAt?: string | null;
}

@Injectable({ providedIn: 'root' })
export class TrainerRequestService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/TrainerRequest`;

  getAll(): Observable<TrainerRequest[]> {
    return this.http.get<TrainerRequest[]>(this.baseUrl);
  }

  getMine(): Observable<TrainerRequest | null> {
    return this.http.get<TrainerRequest | null>(`${this.baseUrl}/me`);
  }

  create(value: {
    bio: string;
    specializations: string[];
    certifications: string[];
    message?: string;
  }): Observable<TrainerRequest> {
    return this.http.post<TrainerRequest>(this.baseUrl, value);
  }

  approve(id: number, note = ''): Observable<TrainerRequest> {
    return this.http.put<TrainerRequest>(`${this.baseUrl}/${id}/approve`, { note });
  }

  reject(id: number, note = ''): Observable<TrainerRequest> {
    return this.http.put<TrainerRequest>(`${this.baseUrl}/${id}/reject`, { note });
  }
}
