import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { TrainerRequest, TrainerRequestService } from './trainer-request.api';
import { environment } from '../../../../environments/environment';

describe('TrainerRequestService', () => {
  let service: TrainerRequestService;
  let http: HttpTestingController;

  const request: TrainerRequest = {
    id: 1,
    userId: 2,
    username: 'ana',
    userFullName: 'Ana Anic',
    email: 'ana@example.com',
    phoneNumber: '+38160111222',
    status: 'Pending',
    bio: 'Bio',
    specializations: ['strength'],
    certifications: ['A'],
    createdAt: '2026-01-01T00:00:00',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [TrainerRequestService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(TrainerRequestService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('gets current user trainer request from /me', () => {
    service.getMine().subscribe(result => expect(result).toEqual(request));

    const req = http.expectOne(`${environment.apiUrl}/TrainerRequest/me`);
    expect(req.request.method).toBe('GET');
    req.flush(request);
  });

  it('creates trainer request with submitted profile data', () => {
    const value = {
      bio: 'Bio',
      specializations: ['strength'],
      certifications: ['A'],
      message: 'Please approve',
    };

    service.create(value).subscribe(result => expect(result).toEqual(request));

    const req = http.expectOne(`${environment.apiUrl}/TrainerRequest`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(value);
    req.flush(request);
  });

  it('approves and rejects trainer requests with note body', () => {
    service.approve(1, 'ok').subscribe(result => expect(result.status).toBe('Approved'));
    const approveReq = http.expectOne(`${environment.apiUrl}/TrainerRequest/1/approve`);
    expect(approveReq.request.method).toBe('PUT');
    expect(approveReq.request.body).toEqual({ note: 'ok' });
    approveReq.flush({ ...request, status: 'Approved' });

    service.reject(1).subscribe(result => expect(result.status).toBe('Rejected'));
    const rejectReq = http.expectOne(`${environment.apiUrl}/TrainerRequest/1/reject`);
    expect(rejectReq.request.method).toBe('PUT');
    expect(rejectReq.request.body).toEqual({ note: '' });
    rejectReq.flush({ ...request, status: 'Rejected' });
  });
});

