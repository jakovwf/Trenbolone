import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, Subject, throwError } from 'rxjs';

import { AvailabilityPage } from './availability-page';
import { TrainerAvailability, TrainerProfile, TrainingService } from '../../training/data-access/training.api';
import { GymSettingsService } from '../../gym/data-access/gym-settings.api';

describe('AvailabilityPage', () => {
  let component: AvailabilityPage;
  let fixture: ComponentFixture<AvailabilityPage>;
  let trainingServiceMock: {
    getMyTrainerProfile: ReturnType<typeof vi.fn>;
    getAvailabilityByTrainer: ReturnType<typeof vi.fn>;
    createAvailability: ReturnType<typeof vi.fn>;
    createAvailabilitiesBulk: ReturnType<typeof vi.fn>;
    deleteAvailability: ReturnType<typeof vi.fn>;
  };
  let gymSettingsServiceMock: {
    get: ReturnType<typeof vi.fn>;
  };

  const profile: TrainerProfile = {
    id: 3,
    userId: 9,
    trainerFullName: 'Trener Test',
    isOnline: true,
    specializations: [],
    certifications: [],
  };

  const slot: TrainerAvailability = {
    id: 10,
    trainerProfileId: 3,
    trainerFullName: 'Trener Test',
    startTime: new Date(Date.now() + 3_600_000).toISOString(),
    endTime: new Date(Date.now() + 7_200_000).toISOString(),
    isAvailable: true,
  };

  beforeEach(async () => {
    trainingServiceMock = {
      getMyTrainerProfile: vi.fn().mockReturnValue(of(profile)),
      getAvailabilityByTrainer: vi.fn().mockReturnValue(of([slot])),
      createAvailability: vi.fn().mockReturnValue(of(slot)),
      createAvailabilitiesBulk: vi.fn().mockReturnValue(of({ createdCount: 2, skippedCount: 0 })),
      deleteAvailability: vi.fn().mockReturnValue(of(void 0)),
    };
    gymSettingsServiceMock = {
      get: vi.fn().mockReturnValue(of({ openTime: '06:00', closeTime: '23:00' })),
    };

    await TestBed.configureTestingModule({
      imports: [AvailabilityPage],
      providers: [
        {
          provide: TrainingService,
          useValue: trainingServiceMock,
        },
        {
          provide: GymSettingsService,
          useValue: gymSettingsServiceMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AvailabilityPage);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();

    expect(component).toBeTruthy();
  });

  it('loads availability after trainer profile is loaded', () => {
    fixture.detectChanges();

    expect(trainingServiceMock.getMyTrainerProfile).toHaveBeenCalled();
    expect(trainingServiceMock.getAvailabilityByTrainer).toHaveBeenCalledWith(profile.id);
    expect(component.availability).toEqual([slot]);
    expect(component.isLoading).toBe(false);
  });

  it('shows an error when availability cannot be loaded', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    trainingServiceMock.getAvailabilityByTrainer.mockReturnValue(throwError(() => ({ error: 'Nema termina' })));

    fixture.detectChanges();

    expect(component.errorMessage).toBe('Nema termina');
    expect(component.isLoading).toBe(false);
    consoleError.mockRestore();
  });

  it('prevents creating availability without date and time', () => {
    fixture.detectChanges();

    component.selectedDate = null;
    component.createAvailability();

    expect(trainingServiceMock.createAvailability).not.toHaveBeenCalled();
    expect(component.errorMessage).toBe('Izaberi datum i vreme termina.');
  });

  it('creates availability for a future slot and reloads availability', () => {
    fixture.detectChanges();
    trainingServiceMock.getAvailabilityByTrainer.mockClear();
    component.selectedDate = new Date(Date.now() + 86_400_000);
    component.selectedStartTime = '10:00';
    component.selectedDurationMinutes = 60;

    component.createAvailability();

    expect(trainingServiceMock.createAvailability).toHaveBeenCalledWith({
      trainerProfileId: profile.id,
      startTime: expect.any(String),
      endTime: expect.any(String),
    });
    expect(component.successMessage).toBe('Termin je dodat.');
    expect(component.isSaving).toBe(false);
    expect(trainingServiceMock.getAvailabilityByTrainer).toHaveBeenCalledWith(profile.id);
  });

  it('translates the overlapping availability error', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    trainingServiceMock.createAvailability.mockReturnValue(throwError(() => ({
      error: 'Trainer already has an overlapping availability.',
    })));
    fixture.detectChanges();
    component.selectedDate = new Date(Date.now() + 86_400_000);
    component.selectedStartTime = '10:00';

    component.createAvailability();

    expect(component.errorMessage).toBe(
      'Trener već ima termin koji se preklapa sa izabranim vremenom.'
    );
    consoleError.mockRestore();
  });

  it('creates working-hour slots with one bulk request and one reload', () => {
    fixture.detectChanges();
    trainingServiceMock.getAvailabilityByTrainer.mockClear();
    component.selectedWorkDays = [0, 1, 2, 3, 4, 5, 6];
    component.workStartTime = '09:00';
    component.workEndTime = '10:00';
    component.workDurationMinutes = 60;
    component.generateDaysAhead = 2;

    component.generateWorkingHours();

    expect(trainingServiceMock.createAvailabilitiesBulk).toHaveBeenCalledTimes(1);
    expect(trainingServiceMock.createAvailabilitiesBulk).toHaveBeenCalledWith({
      trainerProfileId: profile.id,
      slots: expect.arrayContaining([
        expect.objectContaining({ startTime: expect.any(String), endTime: expect.any(String) }),
      ]),
    });
    expect(trainingServiceMock.createAvailability).not.toHaveBeenCalled();
    expect(trainingServiceMock.getAvailabilityByTrainer).toHaveBeenCalledTimes(1);
    expect(component.isGenerating).toBe(false);
  });

  it('does not submit a second bulk request while generation is in progress', () => {
    const bulkResult = new Subject<{ createdCount: number; skippedCount: number }>();
    trainingServiceMock.createAvailabilitiesBulk.mockReturnValue(bulkResult);
    fixture.detectChanges();
    component.selectedWorkDays = [0, 1, 2, 3, 4, 5, 6];
    component.workStartTime = '09:00';
    component.workEndTime = '10:00';
    component.workDurationMinutes = 60;
    component.generateDaysAhead = 2;

    component.generateWorkingHours();
    component.generateWorkingHours();

    expect(trainingServiceMock.createAvailabilitiesBulk).toHaveBeenCalledTimes(1);
    expect(component.isGenerating).toBe(true);
    bulkResult.next({ createdCount: 2, skippedCount: 0 });
    bulkResult.complete();
  });

  it('does not create a single slot while bulk generation is in progress', () => {
    fixture.detectChanges();
    component.isGenerating = true;
    component.selectedDate = new Date(Date.now() + 86_400_000);

    component.createAvailability();

    expect(trainingServiceMock.createAvailability).not.toHaveBeenCalled();
  });

  it('deletes availability and reloads availability', () => {
    fixture.detectChanges();
    trainingServiceMock.getAvailabilityByTrainer.mockClear();

    component.deleteAvailability(slot);

    expect(trainingServiceMock.deleteAvailability).toHaveBeenCalledWith(slot.id);
    expect(component.successMessage).toBe('Termin je obrisan.');
    expect(component.actionId).toBeNull();
    expect(trainingServiceMock.getAvailabilityByTrainer).toHaveBeenCalledWith(profile.id);
  });
});
