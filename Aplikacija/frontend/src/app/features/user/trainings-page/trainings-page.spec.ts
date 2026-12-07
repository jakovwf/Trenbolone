import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { provideRouter } from '@angular/router';

import { TrainingsPage } from './trainings-page';
import { AuthService } from '../../../core/auth/auth-service';
import { TrainingAppointment, TrainingService } from '../../training/data-access/training.api';

describe('TrainingsPage', () => {
  let component: TrainingsPage;
  let fixture: ComponentFixture<TrainingsPage>;
  let authServiceMock: {
    currentUser: ReturnType<typeof vi.fn>;
  };
  let trainingServiceMock: {
    getAppointmentsByUserPaged: ReturnType<typeof vi.fn>;
    cancelAppointment: ReturnType<typeof vi.fn>;
  };

  const appointment: TrainingAppointment = {
    id: 8,
    trainerAvailabilityId: 12,
    userId: 5,
    trainerUserId: 9,
    userFullName: 'Test User',
    trainerFullName: 'Trener Test',
    startTime: new Date(Date.now() + 3_600_000).toISOString(),
    endTime: new Date(Date.now() + 7_200_000).toISOString(),
    status: 'Zakazano',
    createdAt: '2026-01-01T00:00:00Z',
  };

  const pagedResponse = (
    items: TrainingAppointment[],
    page = 1,
    totalPages = 1,
    totalCount = items.length
  ) => ({
    items,
    page,
    pageSize: 10,
    totalCount,
    totalPages,
    hasMore: page < totalPages,
  });

  beforeEach(async () => {
    authServiceMock = {
      currentUser: vi.fn().mockReturnValue({ id: 5, type: 'Korisnik' }),
    };
    trainingServiceMock = {
      getAppointmentsByUserPaged: vi.fn().mockReturnValue(of(pagedResponse([appointment]))),
      cancelAppointment: vi.fn().mockReturnValue(of(void 0)),
    };

    await TestBed.configureTestingModule({
      imports: [TrainingsPage],
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: authServiceMock,
        },
        {
          provide: TrainingService,
          useValue: trainingServiceMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TrainingsPage);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();

    expect(component).toBeTruthy();
  });

  it('loads current user appointments on initialization', () => {
    fixture.detectChanges();

    expect(trainingServiceMock.getAppointmentsByUserPaged).toHaveBeenCalledWith(5, 1, 10);
    expect(component.appointments).toEqual([appointment]);
    expect(component.isLoading).toBe(false);
  });

  it('does not show cancelled appointments', () => {
    const cancelled = { ...appointment, id: 9, status: 'Otkazano' };
    trainingServiceMock.getAppointmentsByUserPaged.mockReturnValue(of(pagedResponse([cancelled, appointment])));

    fixture.detectChanges();

    expect(component.appointments).toEqual([appointment]);
  });

  it('shows an error when no user is loaded', () => {
    authServiceMock.currentUser.mockReturnValue(null);

    fixture.detectChanges();

    expect(trainingServiceMock.getAppointmentsByUserPaged).not.toHaveBeenCalled();
    expect(component.errorMessage).toBe('Korisnik nije učitan.');
  });

  it('shows a load error when training service fails', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    trainingServiceMock.getAppointmentsByUserPaged.mockReturnValue(throwError(() => ({ error: { message: 'Nema treninga' } })));

    fixture.detectChanges();

    expect(component.errorMessage).toBe('Nema treninga');
    expect(component.isLoading).toBe(false);
    consoleError.mockRestore();
  });

  it('loads the selected appointments page', () => {
    trainingServiceMock.getAppointmentsByUserPaged.mockReturnValue(of(pagedResponse([appointment], 1, 3, 21)));
    fixture.detectChanges();
    trainingServiceMock.getAppointmentsByUserPaged.mockClear();
    trainingServiceMock.getAppointmentsByUserPaged.mockReturnValue(of(pagedResponse([appointment], 2, 3, 21)));

    component.setPage(2);

    expect(trainingServiceMock.getAppointmentsByUserPaged).toHaveBeenCalledWith(5, 2, 10);
    expect(component.currentPage).toBe(2);
    expect(component.totalPages).toBe(3);
  });

  it('handles an empty appointments page', () => {
    trainingServiceMock.getAppointmentsByUserPaged.mockReturnValue(of(pagedResponse([], 1, 0, 0)));

    fixture.detectChanges();

    expect(component.appointments).toEqual([]);
    expect(component.totalPages).toBe(1);
  });

  it('cancels an appointment and reloads the list', () => {
    fixture.detectChanges();
    trainingServiceMock.getAppointmentsByUserPaged.mockClear();

    component.cancel(appointment);

    expect(trainingServiceMock.cancelAppointment).toHaveBeenCalledWith(appointment.id);
    expect(trainingServiceMock.getAppointmentsByUserPaged).toHaveBeenCalledWith(5, 1, 10);
    expect(component.actionId).toBeNull();
  });
});
