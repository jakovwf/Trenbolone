import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { TrainingService, TrainerAvailability, TrainerProfile, TrainingAppointment } from './training.api';
import { environment } from '../../../../environments/environment';

describe('TrainingService', () => {
  let service: TrainingService;
  let http: HttpTestingController;

  const trainer: TrainerProfile = {
    id: 1,
    userId: 10,
    username: 'marko',
    isOnline: true,
    specializations: ['strength'],
    certifications: ['cert'],
  };

  const availability: TrainerAvailability = {
    id: 2,
    trainerProfileId: 1,
    trainerFullName: 'Marko Markovic',
    startTime: '2026-01-01T10:00:00',
    endTime: '2026-01-01T11:00:00',
    isAvailable: true,
  };

  const appointment: TrainingAppointment = {
    id: 3,
    trainerAvailabilityId: 2,
    userId: 4,
    trainerUserId: 10,
    userFullName: 'Ana Anic',
    trainerFullName: 'Marko Markovic',
    startTime: availability.startTime,
    endTime: availability.endTime,
    status: 'Pending',
    createdAt: '2026-01-01T09:00:00',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [TrainingService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(TrainingService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('gets trainer by username with encoded slug segment', () => {
    service.getTrainerByUsername('marko trener').subscribe(result => expect(result).toEqual(trainer));

    const req = http.expectOne(`${environment.apiUrl}/TrainerProfile/slug/marko%20trener`);
    expect(req.request.method).toBe('GET');
    req.flush(trainer);
  });

  it('updates trainer profile with explicit body fields', () => {
    const value = { bio: 'Bio', specializations: ['power'], certifications: ['A'] };

    service.updateTrainerProfile(1, value).subscribe(result => expect(result).toEqual(trainer));

    const req = http.expectOne(`${environment.apiUrl}/TrainerProfile/1`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(value);
    req.flush(trainer);
  });

  it('creates and deletes availability on TrainerAvailability endpoint', () => {
    const value = {
      trainerProfileId: 1,
      startTime: availability.startTime,
      endTime: availability.endTime,
    };

    service.createAvailability(value).subscribe(result => expect(result).toEqual(availability));
    const createReq = http.expectOne(`${environment.apiUrl}/TrainerAvailability`);
    expect(createReq.request.method).toBe('POST');
    expect(createReq.request.body).toEqual(value);
    createReq.flush(availability);

    service.deleteAvailability(2).subscribe(result => expect(result).toBeNull());
    const deleteReq = http.expectOne(`${environment.apiUrl}/TrainerAvailability/2`);
    expect(deleteReq.request.method).toBe('DELETE');
    deleteReq.flush(null);
  });

  it('creates availability slots with one bulk request', () => {
    const value = {
      trainerProfileId: 1,
      slots: [
        { startTime: '2026-07-01T09:00:00Z', endTime: '2026-07-01T10:00:00Z' },
        { startTime: '2026-07-01T10:00:00Z', endTime: '2026-07-01T11:00:00Z' },
      ],
    };
    const response = { createdCount: 2, skippedCount: 0 };

    service.createAvailabilitiesBulk(value).subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(`${environment.apiUrl}/TrainerAvailability/bulk`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(value);
    req.flush(response);
  });

  it('books and accepts appointment using TrainingAppointment endpoints', () => {
    service.bookAppointment(2, 4).subscribe(result => expect(result).toEqual(appointment));
    const bookReq = http.expectOne(`${environment.apiUrl}/TrainingAppointment/book`);
    expect(bookReq.request.method).toBe('POST');
    expect(bookReq.request.body).toEqual({ trainerAvailabilityId: 2, userId: 4 });
    bookReq.flush(appointment);

    service.acceptAppointment(3).subscribe(result => expect(result).toEqual({ ...appointment, status: 'Accepted' }));
    const acceptReq = http.expectOne(`${environment.apiUrl}/TrainingAppointment/3/accept`);
    expect(acceptReq.request.method).toBe('PUT');
    expect(acceptReq.request.body).toEqual({});
    acceptReq.flush({ ...appointment, status: 'Accepted' });
  });

  it('gets user appointments with paging params', () => {
    const response = {
      items: [appointment],
      page: 2,
      pageSize: 10,
      totalCount: 12,
      totalPages: 2,
      hasMore: false,
    };

    service.getAppointmentsByUserPaged(4, 2, 10).subscribe(result => expect(result).toEqual(response));

    const req = http.expectOne(request =>
      request.url === `${environment.apiUrl}/TrainingAppointment/user/4/paged` &&
      request.params.get('page') === '2' &&
      request.params.get('pageSize') === '10'
    );
    expect(req.request.method).toBe('GET');
    req.flush(response);
  });
});

