import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../../environments/environment';

export type ScanResult = {
  accessGranted: boolean;
  userName: string;
  denialReason?: string;
  exitedAt?: string;
  scannedAt: string;
};

@Injectable({ providedIn: 'root' })
export class GymAccessApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/GymAccessLog`;

  registerScan(userQrCode: string, scannedAt = new Date().toISOString()) {
    return this.http.post<ScanResult>(this.url, { userQrCode, scannedAt });
  }
}
