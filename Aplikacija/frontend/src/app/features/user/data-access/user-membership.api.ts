import { inject, Injectable } from '@angular/core';
import { environment } from '../../../../environments/environment';
import { HttpClient } from '@angular/common/http';
import { map, Observable } from 'rxjs';
import { MembershipValidResponse } from '../models/valid-membership-response.model';

@Injectable({
  providedIn: 'root',
})
export class UserMembershipService {
  apiUrl = `${environment.apiUrl}/UserMembership`;
  http = inject(HttpClient);

  isActive(userId : number) : Observable<boolean> {
    return this.http
    .get<MembershipValidResponse>(`${this.apiUrl}/user/${userId}/valid`)
    .pipe(
      map(response => response.isValid)
    );
  }


}
