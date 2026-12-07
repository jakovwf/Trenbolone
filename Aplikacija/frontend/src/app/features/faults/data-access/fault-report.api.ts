import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';

export type FaultStatus =
  | 'Pending'
  | 'Under_Review'
  | 'Confirmed'
  | 'Rejected'
  | 'Fixed';

export interface FaultReport {
  id: number;
  userId?: number;
  userName?: string;
  faultTitle: string;
  description: string;
  location: string;
  imageUrl?: string;
  faultStatus: FaultStatus;
  workerNote?: string;
  adminNotified: boolean;
  isFixed: boolean;
  reportedAt?: string;
  fixedAt?: string;
}

export interface CreateFaultReportValue {
  faultTitle: string;
  description: string;
  location: string;
  imageFile?: File | null;
}

interface FaultReportApiResponse extends Omit<FaultReport, 'faultStatus'> {
  faultStatus: FaultStatus | number;
}

const statusFromApi: Record<number, FaultStatus> = {
  0: 'Pending',
  1: 'Under_Review',
  2: 'Confirmed',
  3: 'Rejected',
  4: 'Fixed',
};

const statusToApi: Record<FaultStatus, number> = {
  Pending: 0,
  Under_Review: 1,
  Confirmed: 2,
  Rejected: 3,
  Fixed: 4,
};

@Injectable({ providedIn: 'root' })
export class FaultReportService {
  private readonly base = `${environment.apiUrl}/FaultReport`;

  constructor(private http: HttpClient) {}

  getAll(): Observable<FaultReport[]> {
    return this.http
      .get<FaultReportApiResponse[]>(this.base)
      .pipe(map(reports => reports.map(report => this.normalize(report))));
  }

  getById(id: number): Observable<FaultReport> {
    return this.http
      .get<FaultReportApiResponse>(`${this.base}/${id}`)
      .pipe(map(report => this.normalize(report)));
  }

  updateStatus(id: number, faultStatus: FaultStatus, workerNote?: string): Observable<FaultReport> {
    return this.http
      .patch<FaultReportApiResponse>(`${this.base}/${id}/status`, {
        faultStatus: statusToApi[faultStatus],
        workerNote,
      })
      .pipe(map(report => this.normalize(report)));
  }

  create(value: CreateFaultReportValue, userId: number): Observable<FaultReport> {
    return this.http
      .post<FaultReportApiResponse>(`${this.base}?userId=${userId}`, this.toCreateFormData(value))
      .pipe(map(report => this.normalize(report)));
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }

  private normalize(report: FaultReportApiResponse): FaultReport {
    return {
      ...report,
      faultStatus:
        typeof report.faultStatus === 'number'
          ? statusFromApi[report.faultStatus] ?? 'Pending'
          : report.faultStatus,
    };
  }

  private toCreateFormData(value: CreateFaultReportValue): FormData {
    const formData = new FormData();

    formData.set('faultTitle', value.faultTitle);
    formData.set('description', value.description);
    formData.set('location', value.location);

    if (value.imageFile) {
      formData.set('image', value.imageFile);
    }

    return formData;
  }
}
