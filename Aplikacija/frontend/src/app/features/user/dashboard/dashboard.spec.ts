import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { UserDashboard } from './dashboard';
import { AuthService } from '../../../core/auth/auth-service';
import { User } from '../../../core/auth/models/user.model';
import { TrainerRequestService } from '../../training/data-access/trainer-request.api';
import { ProfileService } from '../../profile/data-access/profile.api';

describe('UserDashboard', () => {
  let component: UserDashboard;
  let fixture: ComponentFixture<UserDashboard>;
  let trainerRequestServiceMock: {
    getMine: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
  };
  let profileServiceMock: {
    regenerateQrCode: ReturnType<typeof vi.fn>;
  };
  let authServiceMock: {
    currentUser: ReturnType<typeof vi.fn>;
    updateCurrentUser: ReturnType<typeof vi.fn>;
  };

  const user = (qrCodeToken: string | null = 'qr-token'): User => ({
    id: 5,
    username: 'user',
    email: 'user@test.com',
    first_name: 'Test',
    last_name: 'User',
    phonenumber: '123',
    adresa: 'Ulica 1',
    profile_img_url: null,
    qr_code_token: qrCodeToken,
    type: 'Korisnik',
    is_active: true,
    created_at: '2026-01-01T00:00:00Z',
    userMembership: null,
  });

  const member = (qrCodeToken: string | null = 'qr-token'): User => ({
    ...user(qrCodeToken),
    userMembership: {
      start_date: '2026-01-01T00:00:00Z',
      end_date: '2026-12-31T23:59:59Z',
    },
  });

  async function createComponent(currentUser: User): Promise<void> {
    authServiceMock.currentUser.mockReturnValue(currentUser);

    fixture = TestBed.createComponent(UserDashboard);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  }

  beforeEach(async () => {
    trainerRequestServiceMock = {
      getMine: vi.fn().mockReturnValue(of(null)),
      create: vi.fn().mockReturnValue(of({ id: 1, status: 'Pending' })),
    };
    profileServiceMock = {
      regenerateQrCode: vi.fn().mockReturnValue(of(member('new-qr-token'))),
    };
    authServiceMock = {
      currentUser: vi.fn().mockReturnValue(user()),
      updateCurrentUser: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [UserDashboard],
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: authServiceMock,
        },
        {
          provide: TrainerRequestService,
          useValue: trainerRequestServiceMock,
        },
        {
          provide: ProfileService,
          useValue: profileServiceMock,
        },
      ],
    }).compileComponents();
  });


  it('should create', async () => {
    await createComponent(user());

    expect(component).toBeTruthy();
  });

  it('loads trainer request status for regular users', async () => {
    await createComponent(user());

    expect(trainerRequestServiceMock.getMine).toHaveBeenCalled();
    expect(component.isRequestLoading).toBe(false);
  });

  it('shows an error when trainer request status fails', async () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    trainerRequestServiceMock.getMine.mockReturnValue(throwError(() => new Error('fail')));

    await createComponent(user());

    expect(component.requestError).toBe('Greška pri učitavanju statusa zahteva.');
    expect(component.isRequestLoading).toBe(false);
    expect(consoleError).toHaveBeenCalled();
    consoleError.mockRestore();
  });

  it('does not render the QR code when the user has no token', async () => {
    await createComponent(user(null));

    expect(fixture.nativeElement.querySelector('qrcode')).toBeNull();
  });

  it('does not render an existing QR token before the user requests a fresh code', async () => {
    await createComponent(user('qr-token'));

    expect(fixture.nativeElement.querySelector('qrcode')).toBeNull();
  });

  it('regenerates and shows a fresh QR code from the dashboard', async () => {
    const updatedUser = member('new-qr-token');
    profileServiceMock.regenerateQrCode.mockReturnValue(of(updatedUser));
    await createComponent(member('qr-token'));

    component.showQrCode();

    expect(profileServiceMock.regenerateQrCode).toHaveBeenCalled();
    expect(authServiceMock.updateCurrentUser).toHaveBeenCalledWith(updatedUser);
    expect(component.user()).toEqual(updatedUser);
    expect(component.showQr).toBe(true);
    expect(fixture.nativeElement.querySelector('.qr-fullscreen qrcode')).not.toBeNull();
    expect(component.isRegeneratingQrCode).toBe(false);
  });

  it('closes the QR code overlay', async () => {
    await createComponent(member('qr-token'));
    component.showQrCode();

    component.closeQrCode();

    expect(component.showQr).toBe(false);
    expect(document.body.style.overflow).toBe('');
  });

  it('prevents trainer request submit when bio is too short', async () => {
    await createComponent(user());

    component.trainerRequestForm.bio = 'kratko';
    component.submitTrainerRequest();

    expect(trainerRequestServiceMock.create).not.toHaveBeenCalled();
    expect(component.requestError).toBe('Bio mora imati najmanje 20 karaktera.');
  });

  it('submits a valid trainer request and resets the form', async () => {
    await createComponent(user());
    component.trainerRequestForm = {
      bio: 'Ovo je dovoljno dug opis iskustva trenera.',
      specializationsText: 'Snaga, Kondicija',
      certificationsText: 'NASM',
      message: 'Hvala',
    };

    component.submitTrainerRequest();

    expect(trainerRequestServiceMock.create).toHaveBeenCalledWith({
      bio: 'Ovo je dovoljno dug opis iskustva trenera.',
      specializations: ['Snaga', 'Kondicija'],
      certifications: ['NASM'],
      message: 'Hvala',
    });
    expect(component.requestSuccess).toBe('Zahtev je poslat adminu.');
    expect(component.isRequestSaving).toBe(false);
  });
});
