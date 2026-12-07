import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { AuthService } from './auth-service';
import { environment } from '../../../environments/environment';
import { AuthResponse } from './models/auth.models';
import { User } from './models/user.model';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  const user: User = {
    id: 1,
    username: 'ana',
    email: 'ana@example.com',
    first_name: 'Ana',
    last_name: 'Anic',
    phonenumber: '+38160111222',
    adresa: 'Test 1',
    type: 'Admin',
    is_active: true,
    created_at: '2026-01-01T00:00:00',
  };

  beforeEach(() => {
    localStorage.clear();

    TestBed.configureTestingModule({
      providers: [AuthService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  it('posts login credentials to Auth/login and stores returned session', () => {
    const response: AuthResponse = { accessToken: 'token-123', user };

    service.login('ana', 'secret').subscribe(result => {
      expect(result).toEqual(response);
      expect(service.accessToken()).toBe('token-123');
      expect(service.currentUser()).toEqual(user);
      expect(localStorage.getItem('accessToken')).toBe('token-123');
    });

    const req = http.expectOne(`${environment.apiUrl}/Auth/login`);
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.body).toEqual({ usernameOrEmail: 'ana', password: 'secret' });
    req.flush(response);
  });

  it('posts register payload to Auth/register and stores returned session', () => {
    const newUser = {
      username: 'ana',
      email: 'ana@example.com',
      password: 'secret123',
      type: 'Korisnik',
      first_name: 'Ana',
      last_name: 'Anic',
      phonenumber: '+38160111222',
      adresa: 'Test 1',
    };
    const response: AuthResponse = { accessToken: 'registered-token', user: { ...user, type: 'Korisnik' } };

    service.register(newUser).subscribe(result => {
      expect(result).toEqual(response);
      expect(service.accessToken()).toBe('registered-token');
    });

    const req = http.expectOne(`${environment.apiUrl}/Auth/register`);
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.body).toEqual(newUser);
    req.flush(response);
  });

  it('refreshes only the access token through Auth/refresh', () => {
    service.refreshAccessToken().subscribe(result => {
      expect(result.accessToken).toBe('fresh-token');
      expect(service.accessToken()).toBe('fresh-token');
      expect(localStorage.getItem('accessToken')).toBe('fresh-token');
    });

    const req = http.expectOne(`${environment.apiUrl}/Auth/refresh`);
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.body).toEqual({});
    req.flush({ accessToken: 'fresh-token' });
  });

  it('refreshes current user from backend and stores updated user', () => {
    const updatedUser: User = {
      ...user,
      userMembership: {
        start_date: '2026-06-16T00:00:00',
        end_date: '2026-07-16T00:00:00',
      },
    };

    service.currentUser.set(user);
    localStorage.setItem('currentUser', JSON.stringify(user));

    service.refreshCurrentUser().subscribe(result => {
      expect(result).toEqual(updatedUser);
      expect(service.currentUser()).toEqual(updatedUser);
      expect(JSON.parse(localStorage.getItem('currentUser') ?? 'null')).toEqual(updatedUser);
    });

    const req = http.expectOne(`${environment.apiUrl}/User/1`);
    expect(req.request.method).toBe('GET');
    req.flush(updatedUser);
  });

  it('posts logout and clears local session', () => {
    localStorage.setItem('accessToken', 'old-token');
    localStorage.setItem('currentUser', JSON.stringify(user));
    service.accessToken.set('old-token');
    service.currentUser.set(user);

    let result: string | undefined;
    service.logout().subscribe(value => result = value);

    const req = http.expectOne(`${environment.apiUrl}/Auth/logout`);
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.responseType).toBe('text');
    req.flush('ok');

    expect(result).toBe('ok');
    expect(service.accessToken()).toBeNull();
    expect(service.currentUser()).toBeNull();
    expect(localStorage.getItem('accessToken')).toBeNull();
  });

  it('returns dashboard URL for current role', () => {
    service.currentUser.set(user);
    expect(service.getDashboardUrl()).toBe('/admin/dashboard');

    service.currentUser.set({ ...user, type: 'Trener' });
    expect(service.getDashboardUrl()).toBe('/trainer/dashboard');

    service.currentUser.set({ ...user, type: 'Radnik' });
    expect(service.getDashboardUrl()).toBe('/staff/dashboard');

    service.currentUser.set({ ...user, type: 'Korisnik' });
    expect(service.getDashboardUrl()).toBe('/app/dashboard');
  });
});

