import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { FaultsPage } from './faults-page';
import { AuthService } from '../../../core/auth/auth-service';
import { FaultReport, FaultReportService } from '../data-access/fault-report.api';

describe('FaultsPage', () => {
  let component: FaultsPage;
  let fixture: ComponentFixture<FaultsPage>;
  let faultReportServiceMock: {
    getAll: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    updateStatus: ReturnType<typeof vi.fn>;
    delete: ReturnType<typeof vi.fn>;
  };

  const report: FaultReport = {
    id: 11,
    userId: 5,
    userName: 'Test User',
    faultTitle: 'Pokvarena traka',
    description: 'Traka ne radi.',
    location: 'Sala 1',
    faultStatus: 'Pending',
    adminNotified: false,
    isFixed: false,
  };

  beforeEach(async () => {
    faultReportServiceMock = {
      getAll: vi.fn().mockReturnValue(of([report])),
      create: vi.fn().mockReturnValue(of(report)),
      updateStatus: vi.fn().mockReturnValue(of({ ...report, faultStatus: 'Fixed' })),
      delete: vi.fn().mockReturnValue(of(void 0)),
    };

    await TestBed.configureTestingModule({
      imports: [FaultsPage],
      providers: [
        {
          provide: FaultReportService,
          useValue: faultReportServiceMock,
        },
        {
          provide: AuthService,
          useValue: {
            currentUser: vi.fn().mockReturnValue({ id: 5, type: 'Admin' }),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(FaultsPage);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();

    expect(component).toBeTruthy();
  });

  it('loads reports on initialization', () => {
    fixture.detectChanges();

    expect(faultReportServiceMock.getAll).toHaveBeenCalled();
    expect(component.reports).toEqual([report]);
    expect(component.pendingCount).toBe(1);
    expect(component.isLoading).toBe(false);
  });

  it('shows an error when reports cannot be loaded', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    faultReportServiceMock.getAll.mockReturnValue(throwError(() => new Error('fail')));

    fixture.detectChanges();

    expect(component.errorMessage).toBe('Greška pri učitavanju kvarova.');
    expect(component.isLoading).toBe(false);
    expect(consoleError).toHaveBeenCalled();
    consoleError.mockRestore();
  });

  it('creates a fault report for the current user', () => {
    fixture.detectChanges();
    component.reportForm = {
      faultTitle: '  Kvar  ',
      description: '  Opis  ',
      location: '  Sala  ',
      imageFile: null,
    };

    component.createReport();

    expect(faultReportServiceMock.create).toHaveBeenCalledWith({
      faultTitle: 'Kvar',
      description: 'Opis',
      location: 'Sala',
      imageFile: null,
    }, 5);
    expect(component.successMessage).toBe('Kvar je uspešno prijavljen.');
    expect(component.isCreating).toBe(false);
  });

  it('updates report status', () => {
    fixture.detectChanges();
    component.statusDrafts[report.id] = 'Fixed';
    component.noteDrafts[report.id] = 'Reseno';

    component.updateStatus(report);

    expect(faultReportServiceMock.updateStatus).toHaveBeenCalledWith(report.id, 'Fixed', 'Reseno');
    expect(component.successMessage).toBe('Status kvara je uspešno ažuriran.');
    expect(component.actionId).toBeNull();
  });
});
