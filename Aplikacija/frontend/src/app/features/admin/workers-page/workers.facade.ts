import { ChangeDetectorRef, DOCUMENT, Inject, Injectable, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import { AdminUserService, WorkerFormValue } from '../data-access/admin-user.api';
import { User } from '../../../core/auth/models/user.model';
import { formatSerbianMobileInput, isValidSerbianMobile, toSerbianPhoneNumber } from '../../../shared/utils/serbian-phone.util';
import { ConfirmationDialogService } from '../../../shared/services/confirmation-dialog.service';

@Injectable()
export class WorkersAdminFacade implements OnInit {
  users: User[] = [];
  selectedWorker: User | null = null;
  workerForm: WorkerFormValue = this.emptyForm();
  isLoading = false;
  actionId: number | null = null;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  constructor(
    private adminUserService: AdminUserService,
    private cdr: ChangeDetectorRef,
    @Inject(DOCUMENT) private document: Document,
    private confirmation: ConfirmationDialogService
  ) {}

  ngOnInit(): void {
    this.loadWorkers();
  }

  get workers(): User[] {
    return this.users.filter(user => user.type === 'Radnik');
  }

  get activeWorkersCount(): number {
    return this.workers.filter(worker => worker.is_active).length;
  }

  loadWorkers(clearMessages = true): void {
    this.isLoading = true;
    this.errorMessage = null;
    if (clearMessages) this.successMessage = null;
    this.cdr.detectChanges();

    this.adminUserService.getAll().subscribe({
      next: users => {
        this.users = users;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Workers load error:', err);
        this.errorMessage = 'Greška pri učitavanju radnika.';
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  selectWorker(worker: User): void {
    this.selectedWorker = worker;
    this.workerForm = {
      username: worker.username,
      email: worker.email,
      password: '',
      first_name: worker.first_name,
      last_name: worker.last_name,
      phonenumber: formatSerbianMobileInput(worker.phonenumber),
      adresa: worker.adresa,
      type: 'Radnik',
    };
    this.scrollToCard('worker-form-card');
  }

  private scrollToCard(id: string): void {
    setTimeout(() => this.document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'nearest' }));
  }

  newWorker(): void {
    this.selectedWorker = null;
    this.workerForm = this.emptyForm();
  }

  onPhoneInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const formatted = formatSerbianMobileInput(input.value);
    input.value = formatted;
    this.workerForm.phonenumber = formatted;
  }

  saveWorker(): void {
    if (!isValidSerbianMobile(this.workerForm.phonenumber)) {
      this.errorMessage = 'Unesite broj telefona u formatu 6X XXX XXX ili 6X XXX XXXX.';
      return;
    }

    this.errorMessage = null;
    this.successMessage = null;
    this.actionId = this.selectedWorker?.id ?? 0;
    this.cdr.detectChanges();

    const requestValue: WorkerFormValue = {
      ...this.workerForm,
      phonenumber: toSerbianPhoneNumber(this.workerForm.phonenumber)!,
    };
    const request: Observable<unknown> = this.selectedWorker
      ? this.adminUserService.updateWorker(this.selectedWorker.id, requestValue)
      : this.adminUserService.createWorker(requestValue);

    request.subscribe({
      next: () => {
        this.successMessage = this.selectedWorker
          ? `Radnik ${this.workerForm.first_name} ${this.workerForm.last_name} je ažuriran.`
          : `Radnik ${this.workerForm.first_name} ${this.workerForm.last_name} je dodat.`;
        this.actionId = null;
        this.newWorker();
        this.loadWorkers(false);
        this.scrollToPageTop();
      },
      error: (err: unknown) => {
        console.error('Worker save error:', err);
        this.errorMessage = this.selectedWorker
          ? 'Greška pri čuvanju radnika.'
          : 'Greška pri kreiranju radnika. Proveri da li imejl ili korisničko ime već postoje.';
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }

  private scrollToPageTop(): void {
    setTimeout(() => this.document.getElementById('workers-page-top')?.scrollIntoView({ behavior: 'smooth', block: 'start' }));
  }

  deleteWorker(worker: User): void {
    this.actionId = worker.id;
    this.errorMessage = null;
    this.successMessage = null;
    this.cdr.detectChanges();

    this.adminUserService.deleteUser(worker.id, `${worker.username}-obrisi`).subscribe({
      next: () => {
        this.successMessage = `Radnik ${worker.first_name} ${worker.last_name} je uklonjen.`;
        if (this.selectedWorker?.id === worker.id) {
          this.newWorker();
        }
        this.actionId = null;
        this.loadWorkers(false);
      },
      error: err => {
        console.error('Worker delete error:', err);
        this.errorMessage = 'Greška pri uklanjanju radnika.';
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }

  requestDeleteWorker(worker: User): void {
    this.confirmation.open({
      title: 'Uklanjanje radnika',
      message: `Da li ste sigurni da želite da uklonite radnika „${worker.first_name} ${worker.last_name}“?`,
      onConfirm: () => this.deleteWorker(worker),
    });
  }

  private emptyForm(): WorkerFormValue {
    return {
      username: '',
      email: '',
      password: '',
      first_name: '',
      last_name: '',
      phonenumber: '',
      adresa: '',
      type: 'Radnik',
    };
  }
}
