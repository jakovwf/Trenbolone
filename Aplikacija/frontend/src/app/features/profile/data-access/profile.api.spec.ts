import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { ProfileService } from './profile.api';
import { environment } from '../../../../environments/environment';
import { User } from '../../../core/auth/models/user.model';

describe('ProfileService', () => {
  let service: ProfileService;
  let http: HttpTestingController;

  const user: User = {
    id: 5,
    username: 'ana',
    email: 'ana@example.com',
    first_name: 'Ana',
    last_name: 'Anic',
    phonenumber: '+38160111222',
    adresa: 'Old address',
    type: 'Korisnik',
    is_active: true,
    created_at: '2026-01-01T00:00:00',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [ProfileService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(ProfileService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('updates profile while preserving immutable auth fields expected by backend DTO', () => {
    const value = {
      first_name: 'Ana',
      last_name: 'Updated',
      phonenumber: '+38160999888',
      grad: 'Nis',
      ulica: 'Nova',
      kucni_broj: '12',
    };

    const updatedUser = {
      ...user,
      first_name: 'Ana',
      last_name: 'Updated',
      phonenumber: '+38160999888',
      adresa: 'Nis, Nova, 12',
    };

    service.updateProfile(user, value).subscribe(result => expect(result).toEqual(updatedUser));

    const req = http.expectOne(`${environment.apiUrl}/User/5`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({
      username: 'ana',
      email: 'ana@example.com',
      password: 'unchanged',
      type: 'Korisnik',
      first_name: 'Ana',
      last_name: 'Updated',
      phonenumber: '+38160999888',
      adresa: 'Nis, Nova, 12',
    });
    req.flush(null);

    const refreshReq = http.expectOne(`${environment.apiUrl}/User/5`);
    expect(refreshReq.request.method).toBe('GET');
    refreshReq.flush(updatedUser);
  });

  it('uploads profile image as multipart form data', () => {
    const file = new File(['avatar'], 'avatar.png', { type: 'image/png' });
    const updatedUser = { ...user, profile_img_url: 'https://cdn.example/avatar.png' };

    service.updateProfileImage(5, file).subscribe(result => expect(result).toEqual(updatedUser));

    const req = http.expectOne(`${environment.apiUrl}/User/5/profile-image`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body instanceof FormData).toBe(true);
    expect(req.request.body.get('image')).toBe(file);
    req.flush(updatedUser);
  });

  it('deletes account with confirmation text', () => {
    service.deleteAccount(5, 'ana-obrisi').subscribe(result => expect(result).toBeNull());

    const req = http.expectOne(`${environment.apiUrl}/User/5`);
    expect(req.request.method).toBe('DELETE');
    expect(req.request.body).toEqual({ confirmation: 'ana-obrisi' });
    req.flush(null);
  });
});

