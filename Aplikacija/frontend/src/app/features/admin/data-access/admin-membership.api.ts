import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

export interface AdminMembership {
  id: number;
  name: string;
  durationDays: number;
  price: number;
  description: string;
  isActive: boolean;
}

export interface MembershipFormValue {
  name: string;
  durationDays: number;
  price: number;
  description: string;
  isActive: boolean;
}

@Injectable({ providedIn: 'root' })
export class AdminMembershipService {
  private readonly base = `${environment.apiUrl}/Membership`;

  constructor(private http: HttpClient) {}

  getAll(): Observable<AdminMembership[]> {
    return this.http.get<AdminMembership[]>(this.base);
  }

  create(value: MembershipFormValue): Observable<AdminMembership> {
    return this.http.post<AdminMembership>(this.base, value);
  }

  update(id: number, value: MembershipFormValue): Observable<AdminMembership> {
    return this.http.put<AdminMembership>(`${this.base}/${id}`, value);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }

  toggleActive(id: number): Observable<AdminMembership> {
    return this.http.patch<AdminMembership>(`${this.base}/${id}/toggle`, {});
  }
}
