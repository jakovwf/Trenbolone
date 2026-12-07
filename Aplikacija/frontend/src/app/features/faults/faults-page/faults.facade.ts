import { Injectable, OnInit, ChangeDetectorRef, Inject, DOCUMENT } from '@angular/core';
import { NgForm } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth-service';
import { CreateFaultReportValue, FaultReport, FaultReportService, FaultStatus } from '../data-access/fault-report.api';
import { apiErrorMessage } from '../../../core/http/api-error.util';
import { ConfirmationDialogService } from '../../../shared/services/confirmation-dialog.service';

@Injectable()
export class FaultsFacade implements OnInit {
  reports: FaultReport[] = [];
  selectedStatus: FaultStatus | 'All' = 'All';
  selectedReport: FaultReport | null = null;
  statusDrafts: Record<number, FaultStatus> = {};
  noteDrafts: Record<number, string> = {};
  reportForm: CreateFaultReportValue = this.emptyReportForm();
  imagePreviewUrl: string | null = null;
  isLoading = false;
  actionId: number | null = null;
  isCreating = false;
  showCreateForm = false;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  readonly statuses: (FaultStatus | 'All')[] = [
    'All',
    'Pending',
    'Under_Review',
    'Confirmed',
    'Rejected',
    'Fixed',
  ];

  constructor(
    private faultReportService: FaultReportService,
    private authService: AuthService,
    private cdr: ChangeDetectorRef,
    @Inject(DOCUMENT) private document: Document,
    private confirmation: ConfirmationDialogService
  ) {}

  ngOnInit(): void {
    this.loadReports();
  }

  get filteredReports(): FaultReport[] {
    if (this.selectedStatus === 'All') {
      return this.reports;
    }

    return this.reports.filter(report => report.faultStatus === this.selectedStatus);
  }

  get pendingCount(): number {
    return this.reports.filter(report =>
      report.faultStatus === 'Pending' || report.faultStatus === 'Under_Review'
    ).length;
  }

  get fixedCount(): number {
    return this.reports.filter(report => report.faultStatus === 'Fixed').length;
  }

  get canDeleteReports(): boolean {
    return this.authService.currentUser()?.type === 'Admin';
  }

  loadReports(): void {
  this.isLoading = true;
  this.errorMessage = null;
  this.successMessage = null;
  this.cdr.detectChanges();

  this.faultReportService.getAll().subscribe({
    next: reports => {
      this.reports = reports;
      this.prepareDrafts(reports);

      if (this.selectedReport) {
        this.selectedReport =
          reports.find(report => report.id === this.selectedReport?.id) ?? null;
      }

      this.isLoading = false;
      this.cdr.detectChanges();
    },
    error: err => {
      console.error('Fault reports error:', err);
      this.errorMessage = 'Greška pri učitavanju kvarova.';
      this.isLoading = false;
      this.cdr.detectChanges();
    },
  });
}

  changeFilter(status: FaultStatus | 'All'): void {
    this.selectedStatus = status;
  }

  selectReport(report: FaultReport): void {
    this.selectedReport = report;
    setTimeout(() => this.document.getElementById('fault-details-card')?.scrollIntoView({
      behavior: 'smooth',
      block: 'nearest',
    }));
  }

  toggleCreateForm(): void {
    if (this.showCreateForm) {
      this.resetCreateForm();
      return;
    }

    this.showCreateForm = !this.showCreateForm;
  }

  onImageSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;

    this.reportForm.imageFile = file;

    if (!file) {
      this.imagePreviewUrl = null;
      return;
    }

    this.imagePreviewUrl = URL.createObjectURL(file);
  }

  createReport(form?: NgForm): void {
    const user = this.authService.currentUser();

    if (!user) {
      this.errorMessage = 'Korisnik nije učitan.';
      return;
    }

    if (form?.invalid) {
      form.control.markAllAsTouched();
      return;
    }

    this.reportForm = {
      faultTitle: this.reportForm.faultTitle.trim(),
      description: this.reportForm.description.trim(),
      location: this.reportForm.location.trim(),
      imageFile: this.reportForm.imageFile,
    };

    this.isCreating = true;
    this.errorMessage = null;
    this.successMessage = null;
    this.cdr.detectChanges();

    this.faultReportService.create(this.reportForm, user.id).subscribe({
      next: created => {
        this.reports = [created, ...this.reports];
        this.prepareDrafts(this.reports);
        this.selectedReport = created;
        this.reportForm = this.emptyReportForm();
        this.imagePreviewUrl = null;
        form?.resetForm(this.reportForm);
        this.showCreateForm = false;
        this.successMessage = 'Kvar je uspešno prijavljen.';
        this.isCreating = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Fault create error:', err);
        this.errorMessage = apiErrorMessage(err, 'Greška pri prijavi kvara.');
        this.isCreating = false;
        this.cdr.detectChanges();
      },
    });
  }

  updateStatus(report: FaultReport): void {
    const nextStatus = this.statusDrafts[report.id];
    const workerNote = this.noteDrafts[report.id]?.trim();

    this.actionId = report.id;
    this.errorMessage = null;
    this.successMessage = null;

    this.faultReportService.updateStatus(report.id, nextStatus, workerNote).subscribe({
      next: updated => {
        this.reports = this.reports.map(item => item.id === updated.id ? updated : item);
        this.selectedReport = null;
        this.statusDrafts[updated.id] = updated.faultStatus;
        this.noteDrafts[updated.id] = updated.workerNote ?? '';
        this.successMessage = 'Status kvara je uspešno ažuriran.';
        this.actionId = null;
        this.cdr.detectChanges();
        this.scrollToPageTop();
      },
      error: err => {
        console.error('Fault status update error:', err);
        this.errorMessage = 'Greška pri ažuriranju statusa kvara.';
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }

  requestUpdateStatus(report: FaultReport): void {
    if (this.statusDrafts[report.id] !== 'Rejected') {
      this.updateStatus(report);
      return;
    }

    this.confirmation.open({
      title: 'Odbijanje prijave kvara',
      message: `Da li ste sigurni da želite da odbijete prijavu „${report.faultTitle}“?`,
      onConfirm: () => this.updateStatus(report),
    });
  }

  private scrollToPageTop(): void {
    setTimeout(() => this.document.getElementById('faults-page-top')?.scrollIntoView({ behavior: 'smooth', block: 'start' }));
  }

  deleteReport(report: FaultReport): void {
    this.actionId = report.id;
    this.errorMessage = null;
    this.successMessage = null;

    this.faultReportService.delete(report.id).subscribe({
      next: () => {
        this.reports = this.reports.filter(item => item.id !== report.id);
        if (this.selectedReport?.id === report.id) {
          this.selectedReport = null;
        }
        this.successMessage = 'Kvar je obrisan.';
        this.actionId = null;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Fault delete error:', err);
        this.errorMessage = 'Greška pri brisanju kvara.';
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }

  requestDeleteReport(report: FaultReport): void {
    this.confirmation.open({
      title: 'Brisanje kvara',
      message: `Da li ste sigurni da želite da obrišete kvar „${report.faultTitle}“?`,
      onConfirm: () => this.deleteReport(report),
    });
  }

  statusLabel(status: FaultStatus | 'All'): string {
    const labels: Record<FaultStatus | 'All', string> = {
      All: 'Svi',
      Pending: 'Na čekanju',
      Under_Review: 'U obradi',
      Confirmed: 'Potvrđen',
      Rejected: 'Odbijen',
      Fixed: 'Resen',
    };

    return labels[status];
  }

  statusClass(status: FaultStatus): string {
    const classes: Record<FaultStatus, string> = {
      Pending: 'status-pending',
      Under_Review: 'status-review',
      Confirmed: 'status-confirmed',
      Rejected: 'status-rejected',
      Fixed: 'status-fixed',
    };

    return classes[status];
  }

  private prepareDrafts(reports: FaultReport[]): void {
    for (const report of reports) {
      this.statusDrafts[report.id] = report.faultStatus;
      this.noteDrafts[report.id] = report.workerNote ?? '';
    }
  }

  private emptyReportForm(): CreateFaultReportValue {
    return {
      faultTitle: '',
      description: '',
      location: '',
      imageFile: null,
    };
  }

  private resetCreateForm(): void {
    this.reportForm = this.emptyReportForm();
    this.imagePreviewUrl = null;
    this.showCreateForm = false;
  }

  private readErrorMessage(error: unknown, fallback: string): string {
    const response = error as {
      status?: number;
      error?: string | { title?: string; message?: string; errors?: Record<string, string[]> };
    };
    const responseError = response.error;

    if (typeof responseError === 'string' && responseError.trim()) {
      return responseError;
    }

    if (response.status === 415) {
      return 'Backend očekuje novi format za otpremanje slike. Ponovo pokreni backend servis pa pokušaj ponovo.';
    }

    if (responseError && typeof responseError !== 'string' && responseError.errors) {
      const messages = Object.values(responseError.errors).flat();
      if (messages.length > 0) {
        return messages.join(' ');
      }
    }

    if (responseError && typeof responseError !== 'string' && responseError.message) {
      return responseError.message;
    }

    if (responseError && typeof responseError !== 'string' && responseError.title) {
      return responseError.title;
    }

    return fallback;
  }
}
