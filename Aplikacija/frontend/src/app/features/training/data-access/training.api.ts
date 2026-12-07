import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

export interface TrainerProfile {
  id: number;
  userId: number;
  username?: string | null;
  trainerFullName?: string;
  bio?: string;
  isOnline: boolean;
  specializations: string[];
  certifications: string[];
  profileImageUrl?: string | null;
}

export interface TrainerAvailability {
  id: number;
  trainerProfileId: number;
  trainerFullName: string;
  startTime: string;
  endTime: string;
  isAvailable: boolean;
}

export interface TrainingAppointment {
  id: number;
  trainerAvailabilityId: number;
  userId: number;
  trainerUserId: number;
  userFullName: string;
  trainerFullName: string;
  startTime: string;
  endTime: string;
  status: string;
  createdAt: string;
  cancelledAt?: string | null;
}

export interface PagedTrainingAppointments {
  items: TrainingAppointment[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasMore: boolean;
}

export interface CreateAvailabilityValue {
  trainerProfileId: number;
  startTime: string;
  endTime: string;
}

export interface BulkCreateAvailabilityValue {
  trainerProfileId: number;
  slots: Array<Pick<CreateAvailabilityValue, 'startTime' | 'endTime'>>;
}

export interface BulkCreateAvailabilityResponse {
  createdCount: number;
  skippedCount: number;
}

export interface UpdateTrainerProfileValue {
  bio: string;
  specializations: string[];
  certifications: string[];
}

@Injectable({ providedIn: 'root' })
export class TrainingService {
  private readonly http = inject(HttpClient);
  private readonly trainerProfileBase = `${environment.apiUrl}/TrainerProfile`;
  private readonly availabilityBase = `${environment.apiUrl}/TrainerAvailability`;
  private readonly appointmentBase = `${environment.apiUrl}/TrainingAppointment`;

  getTrainers(): Observable<TrainerProfile[]> {
    return this.http.get<TrainerProfile[]>(this.trainerProfileBase);
  }

  getTrainer(id: number): Observable<TrainerProfile> {
    return this.http.get<TrainerProfile>(`${this.trainerProfileBase}/${id}`);
  }

  getTrainerByUsername(username: string): Observable<TrainerProfile> {
    return this.http.get<TrainerProfile>(`${this.trainerProfileBase}/slug/${encodeURIComponent(username)}`);
  }

  getMyTrainerProfile(): Observable<TrainerProfile> {
    return this.http.get<TrainerProfile>(`${this.trainerProfileBase}/me`);
  }

  updateTrainerProfile(id: number, value: UpdateTrainerProfileValue): Observable<TrainerProfile> {
    return this.http.put<TrainerProfile>(`${this.trainerProfileBase}/${id}`, {
      bio: value.bio,
      specializations: value.specializations,
      certifications: value.certifications,
    });
  }

  getAvailabilityByTrainer(trainerProfileId: number): Observable<TrainerAvailability[]> {
    return this.http.get<TrainerAvailability[]>(`${this.availabilityBase}/trainer/${trainerProfileId}`);
  }

  createAvailability(value: CreateAvailabilityValue): Observable<TrainerAvailability> {
    return this.http.post<TrainerAvailability>(this.availabilityBase, value);
  }

  createAvailabilitiesBulk(value: BulkCreateAvailabilityValue): Observable<BulkCreateAvailabilityResponse> {
    return this.http.post<BulkCreateAvailabilityResponse>(`${this.availabilityBase}/bulk`, value);
  }

  deleteAvailability(id: number): Observable<void> {
    return this.http.delete<void>(`${this.availabilityBase}/${id}`);
  }

  bookAppointment(trainerAvailabilityId: number, userId: number): Observable<TrainingAppointment> {
    return this.http.post<TrainingAppointment>(`${this.appointmentBase}/book`, {
      trainerAvailabilityId,
      userId,
    });
  }

  getAppointmentsByUser(userId: number): Observable<TrainingAppointment[]> {
    return this.http.get<TrainingAppointment[]>(`${this.appointmentBase}/user/${userId}`);
  }

  getAppointmentsByUserPaged(userId: number, page: number, pageSize: number): Observable<PagedTrainingAppointments> {
    return this.http.get<PagedTrainingAppointments>(`${this.appointmentBase}/user/${userId}/paged`, {
      params: { page, pageSize },
    });
  }

  getAppointmentsByTrainer(trainerProfileId: number): Observable<TrainingAppointment[]> {
    return this.http.get<TrainingAppointment[]>(`${this.appointmentBase}/trainer/${trainerProfileId}`);
  }

  acceptAppointment(id: number): Observable<TrainingAppointment> {
    return this.http.put<TrainingAppointment>(`${this.appointmentBase}/${id}/accept`, {});
  }

  completeAppointment(id: number): Observable<TrainingAppointment> {
    return this.http.put<TrainingAppointment>(`${this.appointmentBase}/${id}/complete`, {});
  }

  cancelAppointment(id: number): Observable<void> {
    return this.http.put<void>(`${this.appointmentBase}/${id}/cancel`, {});
  }
}
