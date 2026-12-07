import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { AppointmentsPage } from './appointments-page';
import { TrainerProfile, TrainingAppointment, TrainingService } from '../../training/data-access/training.api';

describe('AppointmentsPage', () => {
  let component: AppointmentsPage;
  let fixture: ComponentFixture<AppointmentsPage>;
  let trainingServiceMock: {
    getMyTrainerProfile: ReturnType<typeof vi.fn>;
    getAppointmentsByTrainer: ReturnType<typeof vi.fn>;
    acceptAppointment: ReturnType<typeof vi.fn>;
    completeAppointment: ReturnType<typeof vi.fn>;
    cancelAppointment: ReturnType<typeof vi.fn>;
  };

  const profile: TrainerProfile = {
    id: 3,
    userId: 9,
    trainerFullName: 'Trener Test',
    isOnline: true,
    specializations: [],
    certifications: [],
  };

  const appointment: TrainingAppointment = {
    id: 4,
    trainerAvailabilityId: 12,
    userId: 5,
    trainerUserId: 9,
    userFullName: 'Test User',
    trainerFullName: 'Trener Test',
    startTime: new Date(Date.now() - 60_000).toISOString(),
    endTime: new Date(Date.now() + 60_000).toISOString(),
    status: 'Zakazano',
    createdAt: '2026-01-01T00:00:00Z',
  };

  const appointments = (count: number): TrainingAppointment[] =>
    Array.from({ length: count }, (_, index) => ({
      ...appointment,
      id: index + 1,
      startTime: new Date(Date.parse(appointment.startTime) + index * 60_000).toISOString(),
    }));

  beforeEach(async () => {
    trainingServiceMock = {
      getMyTrainerProfile: vi.fn().mockReturnValue(of(profile)),
      getAppointmentsByTrainer: vi.fn().mockReturnValue(of([appointment])),
      acceptAppointment: vi.fn().mockReturnValue(of({ ...appointment, status: 'Prihvaceno' })),
      completeAppointment: vi.fn().mockReturnValue(of({ ...appointment, status: 'Zavrseno' })),
      cancelAppointment: vi.fn().mockReturnValue(of(void 0)),
    };

    await TestBed.configureTestingModule({
      imports: [AppointmentsPage],
      providers: [
        {
          provide: TrainingService,
          useValue: trainingServiceMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AppointmentsPage);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();

    expect(component).toBeTruthy();
  });

  it('loads trainer appointments after profile is loaded', () => {
    fixture.detectChanges();

    expect(trainingServiceMock.getMyTrainerProfile).toHaveBeenCalled();
    expect(trainingServiceMock.getAppointmentsByTrainer).toHaveBeenCalledWith(profile.id);
    expect(component.appointments).toEqual([appointment]);
    expect(component.isLoading).toBe(false);
  });

  it('accepts an appointment and reloads the list', () => {
    fixture.detectChanges();
    trainingServiceMock.getAppointmentsByTrainer.mockClear();

    component.accept(appointment);

    expect(trainingServiceMock.acceptAppointment).toHaveBeenCalledWith(appointment.id);
    expect(component.successMessage).toBe('Trening je prihvacen.');
    expect(trainingServiceMock.getAppointmentsByTrainer).toHaveBeenCalledWith(profile.id);
  });

  it('shows action error when accepting fails', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    trainingServiceMock.acceptAppointment.mockReturnValue(throwError(() => ({ error: { message: 'Nije moguce' } })));
    fixture.detectChanges();

    component.accept(appointment);

    expect(component.errorMessage).toBe('Nije moguce');
    expect(component.actionId).toBeNull();
    consoleError.mockRestore();
  });

  it('shows ten appointments per page and changes pages', () => {
    trainingServiceMock.getAppointmentsByTrainer.mockReturnValue(of(appointments(11)));
    fixture.detectChanges();

    expect(component.totalPages).toBe(2);
    expect(component.pagedAppointments).toHaveLength(10);
    expect(fixture.nativeElement.querySelector('.appointments-pagination')).not.toBeNull();

    component.setPage(2);

    expect(component.currentPage).toBe(2);
    expect(component.pagedAppointments).toHaveLength(1);
  });

  it('does not show pagination for ten or fewer appointments', () => {
    trainingServiceMock.getAppointmentsByTrainer.mockReturnValue(of(appointments(10)));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.appointments-pagination')).toBeNull();
  });

  it('keeps the current page within range after the list shrinks', () => {
    trainingServiceMock.getAppointmentsByTrainer.mockReturnValueOnce(of(appointments(11)));
    fixture.detectChanges();
    component.setPage(2);

    trainingServiceMock.getAppointmentsByTrainer.mockReturnValueOnce(of(appointments(10)));
    component.loadAppointments();

    expect(component.currentPage).toBe(1);
    expect(component.totalPages).toBe(1);
  });
});
