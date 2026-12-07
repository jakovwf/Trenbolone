import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Html5Qrcode } from 'html5-qrcode';
import { of } from 'rxjs';

import { Scan } from './scan';
import { GymAccessApi } from '../data-access/gym-access.api';

const scannerMock = {
  start: vi.fn((..._args: unknown[]) => Promise.resolve(null)),
  stop: vi.fn(() => Promise.resolve()),
  clear: vi.fn(() => undefined),
  getCameras: vi.fn(() => Promise.resolve([{ id: 'back-camera', label: 'Back Camera' }])),
};

describe('Scan', () => {
  let component: Scan;
  let fixture: ComponentFixture<Scan>;
  let gymAccessApiMock: {
    registerScan: ReturnType<typeof vi.fn>;
  };

  beforeAll(() => {
    vi.spyOn(Html5Qrcode, 'getCameras').mockImplementation(scannerMock.getCameras);
    vi.spyOn(Html5Qrcode.prototype, 'start').mockImplementation(scannerMock.start);
    vi.spyOn(Html5Qrcode.prototype, 'stop').mockImplementation(scannerMock.stop);
    vi.spyOn(Html5Qrcode.prototype, 'clear').mockImplementation(scannerMock.clear);
  });

  beforeEach(async () => {
    scannerMock.start.mockClear();
    scannerMock.stop.mockClear();
    scannerMock.clear.mockClear();
    scannerMock.getCameras.mockClear();
    gymAccessApiMock = {
      registerScan: vi.fn().mockReturnValue(of({
        accessGranted: true,
        userName: 'Test User',
        scannedAt: '2026-01-01T00:00:00Z',
      })),
    };

    await TestBed.configureTestingModule({
      imports: [Scan],
      providers: [
        {
          provide: GymAccessApi,
          useValue: gymAccessApiMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Scan);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('shows scanner when opened', async () => {
    vi.useFakeTimers();

    component.openScanner();
    await vi.runAllTimersAsync();

    expect(component.scannerVisible()).toBe(true);
    expect(scannerMock.start).toHaveBeenCalled();
    vi.useRealTimers();
  });

  it('posts decoded QR text and stores success result', async () => {
    component.scannerVisible.set(true);
    fixture.detectChanges();
    await (component as unknown as { initScanner: () => Promise<void> }).initScanner();
    const onSuccess = scannerMock.start.mock.calls[0][2] as (decodedText: string) => void;

    onSuccess('qr-token');
    await vi.waitFor(() => expect(gymAccessApiMock.registerScan).toHaveBeenCalled());

    expect(scannerMock.clear).toHaveBeenCalled();
    expect(gymAccessApiMock.registerScan).toHaveBeenCalledWith('qr-token');
    expect(component.scannerVisible()).toBe(false);
    expect(component.scanStatus()).toBe('success');
  });

  it('marks denied scans from the backend response', async () => {
    gymAccessApiMock.registerScan.mockReturnValue(of({
      accessGranted: false,
      userName: 'Test User',
      denialReason: 'Nema clanarinu',
      scannedAt: '2026-01-01T00:00:00Z',
    }));
    component.scannerVisible.set(true);
    fixture.detectChanges();
    await (component as unknown as { initScanner: () => Promise<void> }).initScanner();
    const onSuccess = scannerMock.start.mock.calls[0][2] as (decodedText: string) => void;

    onSuccess('qr-token');
    await vi.waitFor(() => expect(component.scanStatus()).toBe('denied'));

    expect(component.scanStatus()).toBe('denied');
    expect(component.scanResult()?.denialReason).toBe('Nema clanarinu');
  });
});
