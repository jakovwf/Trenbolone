import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { TrainerDashboard } from './dashboard';
import { AuthService } from '../../../core/auth/auth-service';
import { TrainerProfile, TrainingAppointment, TrainingService } from '../../training/data-access/training.api';
import { ProfileService } from '../../profile/data-access/profile.api';

describe('TrainerDashboard', () => {
  let component: TrainerDashboard;
  let fixture: ComponentFixture<TrainerDashboard>;
  let trainingServiceMock: {
    getMyTrainerProfile: ReturnType<typeof vi.fn>;
    getAppointmentsByTrainer: ReturnType<typeof vi.fn>;
  };

  const profile: TrainerProfile = {
    id: 3,
    userId: 9,
    trainerFullName: 'Trener Test',
    bio: 'Bio',
    isOnline: true,
    specializations: ['Snaga'],
    certifications: [],
    profileImageUrl: '/trainer.png',
  };

  const appointment: TrainingAppointment = {
    id: 4,
    trainerAvailabilityId: 12,
    userId: 5,
    trainerUserId: 9,
    userFullName: 'Test User',
    trainerFullName: 'Trener Test',
    startTime: new Date(Date.now() + 60_000).toISOString(),
    endTime: new Date(Date.now() + 120_000).toISOString(),
    status: 'Zakazano',
    createdAt: '2026-01-01T00:00:00Z',
  };

  beforeEach(async () => {
    trainingServiceMock = {
      getMyTrainerProfile: vi.fn().mockReturnValue(of(profile)),
      getAppointmentsByTrainer: vi.fn().mockReturnValue(of([appointment])),
    };

    await TestBed.configureTestingModule({
      imports: [TrainerDashboard],
      providers: [
        provideRouter([]),
        {
          provide: TrainingService,
          useValue: trainingServiceMock,
        },
        {
          provide: AuthService,
          useValue: {
            currentUser: vi.fn().mockReturnValue({ profile_img_url: '/fallback.png' }),
            updateCurrentUser: vi.fn(),
          },
        },
        { provide: ProfileService, useValue: { regenerateQrCode: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TrainerDashboard);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();

    expect(component).toBeTruthy();
  });

  it('loads profile and appointments on initialization', () => {
    fixture.detectChanges();

    expect(trainingServiceMock.getMyTrainerProfile).toHaveBeenCalled();
    expect(trainingServiceMock.getAppointmentsByTrainer).toHaveBeenCalledWith(profile.id);
    expect(component.trainerProfile).toEqual(profile);
    expect(component.upcomingAppointments).toEqual([appointment]);
    expect(component.scheduledCount).toBe(1);
    expect(component.isLoading).toBe(false);
  });

  it('shows an error when profile loading fails', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    trainingServiceMock.getMyTrainerProfile.mockReturnValue(throwError(() => ({ error: 'Nema profila' })));

    fixture.detectChanges();

    expect(component.errorMessage).toBe('Nema profila');
    expect(component.isLoading).toBe(false);
    expect(trainingServiceMock.getAppointmentsByTrainer).not.toHaveBeenCalled();
    consoleError.mockRestore();
  });
});
