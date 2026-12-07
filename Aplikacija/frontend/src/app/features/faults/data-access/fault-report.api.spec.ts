import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { FaultReport, FaultReportService } from './fault-report.api';
import { environment } from '../../../../environments/environment';

describe('FaultReportService', () => {
  let service: FaultReportService;
  let http: HttpTestingController;

  const report: FaultReport = {
    id: 1,
    userId: 2,
    userName: 'Ana',
    faultTitle: 'Broken treadmill',
    description: 'Belt slips',
    location: 'Cardio room',
    faultStatus: 'Pending',
    adminNotified: false,
    isFixed: false,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [FaultReportService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(FaultReportService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('normalizes numeric statuses from getAll response', () => {
    service.getAll().subscribe(result => {
      expect(result[0].faultStatus).toBe('Confirmed');
      expect(result[1].faultStatus).toBe('Fixed');
    });

    const req = http.expectOne(`${environment.apiUrl}/FaultReport`);
    expect(req.request.method).toBe('GET');
    req.flush([
      { ...report, faultStatus: 2 },
      { ...report, id: 2, faultStatus: 4 },
    ]);
  });

  it('updates status by sending backend enum number and worker note', () => {
    service.updateStatus(1, 'Under_Review', 'Checking').subscribe(result => {
      expect(result.faultStatus).toBe('Under_Review');
    });

    const req = http.expectOne(`${environment.apiUrl}/FaultReport/1/status`);
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual({ faultStatus: 1, workerNote: 'Checking' });
    req.flush({ ...report, faultStatus: 1, workerNote: 'Checking' });
  });

  it('creates report with userId query string and multipart body', () => {
    const imageFile = new File(['fault'], 'fault.png', { type: 'image/png' });

    service.create({
      faultTitle: 'Broken treadmill',
      description: 'Belt slips',
      location: 'Cardio room',
      imageFile,
    }, 2).subscribe(result => expect(result).toEqual(report));

    const req = http.expectOne(`${environment.apiUrl}/FaultReport?userId=2`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);
    const formData = req.request.body;
    expect(formData.get('faultTitle')).toBe('Broken treadmill');
    expect(formData.get('description')).toBe('Belt slips');
    expect(formData.get('location')).toBe('Cardio room');
    expect(formData.get('image')).toBe(imageFile);
    req.flush(report);
  });
});

