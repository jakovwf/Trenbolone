import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';

import { Dashboard } from './dashboard';
import { AuthService } from '../../../core/auth/auth-service';
import { User } from '../../../core/auth/models/user.model';
import { ProfileService } from '../../profile/data-access/profile.api';

describe('Dashboard', () => {
  let component: Dashboard;
  let fixture: ComponentFixture<Dashboard>;
  const currentUserSignal = signal<User | null>(null);

  const worker = (qrCodeToken: string | null = 'worker-token'): User => ({
    id: 6,
    username: 'worker',
    email: 'worker@test.com',
    first_name: 'Rad',
    last_name: 'Nik',
    phonenumber: '123',
    adresa: 'Ulica 1',
    profile_img_url: null,
    qr_code_token: qrCodeToken,
    type: 'Radnik',
    is_active: true,
    created_at: '2026-01-01T00:00:00Z',
    userMembership: null,
  });

  function createComponent(user: User): void {
    currentUserSignal.set(user);
    fixture = TestBed.createComponent(Dashboard);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Dashboard],
      providers: [
        {
          provide: AuthService,
          useValue: {
            currentUser: currentUserSignal,
            updateCurrentUser: vi.fn(),
          },
        },
        { provide: ProfileService, useValue: { regenerateQrCode: vi.fn() } },
      ],
    }).compileComponents();
  });

  afterEach(() => currentUserSignal.set(null));

  it('should create', () => {
    createComponent(worker());

    expect(component).toBeTruthy();
  });

  it('does not render the QR code when the worker has no token', () => {
    createComponent(worker(null));

    expect(fixture.nativeElement.querySelector('qrcode')).toBeNull();
  });

  it('exposes the button for the personal access QR code', () => {
    createComponent(worker('worker-token'));

    expect(fixture.nativeElement.querySelector('.qr-show-btn')?.textContent).toContain('Prikaži QR kod');
  });
});
