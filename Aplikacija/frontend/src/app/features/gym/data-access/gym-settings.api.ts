import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

export interface GymSettings {
  id: number;
  name: string;
  description: string;
  address: string;
  city: string;
  phone: string;
  email: string;
  openTime: string;
  closeTime: string;
  mapEmbedUrl: string;
  updatedAt: string;
}

export type GymSettingsFormValue = Omit<GymSettings, 'id' | 'updatedAt'>;

@Injectable({ providedIn: 'root' })
export class GymSettingsService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/GymSettings`;

  get(): Observable<GymSettings> {
    return this.http.get<GymSettings>(this.base);
  }

  update(value: GymSettingsFormValue): Observable<GymSettings> {
    return this.http.put<GymSettings>(this.base, value);
  }
}
