import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../../environments/environment';
import { Observable } from 'rxjs';
import { Membership } from '../models/membership.model';

@Injectable({
  providedIn: 'root',
})
export class MembershipService {
  apiUrl = `${environment.apiUrl}/Membership`;
  http = inject(HttpClient);
  private readonly membershipImagesByName: Record<string, string> = {
    'Mesečna': 'https://res.cloudinary.com/dkdgy6r9c/image/upload/v1782159921/08cb2e93-0d5f-4e48-a95d-cea36d69b693_rrgjia.png',
    'Tromesečna': 'https://res.cloudinary.com/dkdgy6r9c/image/upload/v1782159918/927d41be-c987-4adf-a49b-d2c5fdca52ff_fh6szy.png',
    'Polugodišnja': 'https://res.cloudinary.com/dkdgy6r9c/image/upload/v1782159920/660a477a-7507-4912-9b6a-3a3bde7b4878_wjstjg.png',
    'Godišnja': 'https://res.cloudinary.com/dkdgy6r9c/image/upload/v1782160757/0dd5a63f-3b7a-4c50-9eaf-e538198cefd2_sggo1b.png',
  };

  getAll() : Observable<Membership[]> {
    return this.http.get<Membership[]>(this.apiUrl);
  }

  getImageUrl(membership : Membership): string{
    return this.membershipImagesByName[membership.name] ?? '';
  }
}
