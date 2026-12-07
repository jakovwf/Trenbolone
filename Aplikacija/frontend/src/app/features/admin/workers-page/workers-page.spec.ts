import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { WorkersPage } from './workers-page';
import { AdminUserService, WorkerFormValue } from '../data-access/admin-user.api';
import { User } from '../../../core/auth/models/user.model';

describe('WorkersPage', () => {
  let component: WorkersPage;
  let fixture: ComponentFixture<WorkersPage>;
  let adminUserServiceMock: {
    getAll: ReturnType<typeof vi.fn>;
    createWorker: ReturnType<typeof vi.fn>;
    updateWorker: ReturnType<typeof vi.fn>;
    deleteUser: ReturnType<typeof vi.fn>;
  };

  const worker: User = {
    id: 7,
    username: 'worker',
    email: 'worker@test.com',
    first_name: 'Rad',
    last_name: 'Nik',
    phonenumber: '123',
    adresa: 'Ulica 1',
    type: 'Radnik',
    is_active: true,
    created_at: '2026-01-01T00:00:00Z',
  };

  const admin: User = {
    ...worker,
    id: 1,
    username: 'admin',
    email: 'admin@test.com',
    type: 'Admin',
  };

  beforeEach(async () => {
    adminUserServiceMock = {
      getAll: vi.fn().mockReturnValue(of([worker, admin])),
      createWorker: vi.fn().mockReturnValue(of({})),
      updateWorker: vi.fn().mockReturnValue(of(void 0)),
      deleteUser: vi.fn().mockReturnValue(of(void 0)),
    };

    await TestBed.configureTestingModule({
      imports: [WorkersPage],
      providers: [
        {
          provide: AdminUserService,
          useValue: adminUserServiceMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(WorkersPage);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    fixture.detectChanges();

    expect(component).toBeTruthy();
  });

  it('loads workers and filters out non-worker users', () => {
    fixture.detectChanges();

    expect(adminUserServiceMock.getAll).toHaveBeenCalled();
    expect(component.workers).toEqual([worker]);
    expect(component.activeWorkersCount).toBe(1);
    expect(component.isLoading).toBe(false);
  });

  it('shows an error when workers cannot be loaded', () => {
    const consoleError = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    adminUserServiceMock.getAll.mockReturnValue(throwError(() => new Error('fail')));

    fixture.detectChanges();

    expect(component.errorMessage).toBe('Greška pri učitavanju radnika.');
    expect(component.isLoading).toBe(false);
    expect(consoleError).toHaveBeenCalled();
    consoleError.mockRestore();
  });

  it('creates a worker from the form and reloads the list', () => {
    fixture.detectChanges();
    adminUserServiceMock.getAll.mockClear();
    const formValue: WorkerFormValue = {
      username: 'new-worker',
      email: 'new@test.com',
      password: 'pass',
      first_name: 'New',
      last_name: 'Worker',
      phonenumber: '456',
      adresa: 'Ulica 2',
      type: 'Radnik',
    };
    component.workerForm = formValue;

    component.saveWorker();

    expect(adminUserServiceMock.createWorker).toHaveBeenCalledWith(formValue);
    expect(adminUserServiceMock.getAll).toHaveBeenCalled();
    expect(component.actionId).toBeNull();
  });

  it('deletes a worker and reloads the list', () => {
    fixture.detectChanges();
    adminUserServiceMock.getAll.mockClear();

    component.deleteWorker(worker);

    expect(adminUserServiceMock.deleteUser).toHaveBeenCalledWith(worker.id, `${worker.username}-obrisi`);
    expect(adminUserServiceMock.getAll).toHaveBeenCalled();
    expect(component.actionId).toBeNull();
  });
});
