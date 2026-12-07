import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth-service';
import { authInterceptor } from './auth-interceptor';

describe('authInterceptor', () => {
  let httpClient: HttpClient;
  let http: HttpTestingController;
  let authService: {
    accessToken: ReturnType<typeof signal<string | null>>;
    refreshAccessToken: ReturnType<typeof vi.fn>;
    clearSession: ReturnType<typeof vi.fn>;
  };
  let router: { url: string; navigate: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    authService = {
      accessToken: signal<string | null>('access-token'),
      refreshAccessToken: vi.fn(),
      clearSession: vi.fn(),
    };
    router = {
      url: '/app/dashboard',
      navigate: vi.fn().mockResolvedValue(true),
    };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: authService },
        { provide: Router, useValue: router },
      ],
    });

    httpClient = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('adds bearer token to backend API requests', () => {
    httpClient.get(`${environment.apiUrl}/Product`).subscribe(result => {
      expect(result).toEqual({ ok: true });
    });

    const req = http.expectOne(`${environment.apiUrl}/Product`);
    expect(req.request.headers.get('Authorization')).toBe('Bearer access-token');
    req.flush({ ok: true });
  });

  it('does not add Authorization header when token is missing', () => {
    authService.accessToken.set(null);

    httpClient.get(`${environment.apiUrl}/Product`).subscribe(result => {
      expect(result).toEqual({ ok: true });
    });

    const req = http.expectOne(`${environment.apiUrl}/Product`);
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({ ok: true });
  });

  it('does not add Authorization header to auth endpoints', () => {
    httpClient.post(`${environment.apiUrl}/Auth/login`, {}).subscribe(result => {
      expect(result).toEqual({ ok: true });
    });

    const req = http.expectOne(`${environment.apiUrl}/Auth/login`);
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({ ok: true });
  });

  it('refreshes token on 401 and retries original request once', () => {
    authService.refreshAccessToken.mockReturnValue(of({ accessToken: 'fresh-token' }));

    httpClient.get(`${environment.apiUrl}/User/1`).subscribe(result => {
      expect(result).toEqual({ id: 1 });
    });

    const firstReq = http.expectOne(`${environment.apiUrl}/User/1`);
    expect(firstReq.request.headers.get('Authorization')).toBe('Bearer access-token');
    firstReq.flush('expired', { status: 401, statusText: 'Unauthorized' });

    const retryReq = http.expectOne(`${environment.apiUrl}/User/1`);
    expect(authService.refreshAccessToken).toHaveBeenCalledOnce();
    expect(retryReq.request.headers.get('Authorization')).toBe('Bearer fresh-token');
    retryReq.flush({ id: 1 });
  });

  it('clears session when refresh fails after a 401', () => {
    const refreshError = new HttpErrorResponse({ status: 401, statusText: 'Unauthorized' });
    authService.refreshAccessToken.mockReturnValue(throwError(() => refreshError));

    httpClient.get(`${environment.apiUrl}/User/1`).subscribe({
      error: error => expect(error).toBe(refreshError),
    });

    const req = http.expectOne(`${environment.apiUrl}/User/1`);
    req.flush('expired', { status: 401, statusText: 'Unauthorized' });

    expect(authService.clearSession).toHaveBeenCalledOnce();
  });
});

