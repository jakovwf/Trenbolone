import { ChangeDetectorRef, Injectable, OnInit, inject } from '@angular/core';
import { TrainerRequest, TrainerRequestService } from '../../training/data-access/trainer-request.api';
import { ConfirmationDialogService } from '../../../shared/services/confirmation-dialog.service';

@Injectable()
export class TrainerRequestsAdminFacade implements OnInit {
  private readonly trainerRequestService = inject(TrainerRequestService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly confirmation = inject(ConfirmationDialogService);

  requests: TrainerRequest[] = [];
  actionId: number | null = null;
  isLoading = false;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  get pendingRequests(): TrainerRequest[] {
    return this.requests.filter(request => request.status === 'Pending');
  }

  get reviewedRequests(): TrainerRequest[] {
    return this.requests.filter(request => request.status !== 'Pending');
  }

  ngOnInit(): void {
    this.loadRequests();
  }

  loadRequests(): void {
    this.isLoading = true;
    this.errorMessage = null;
    this.successMessage = null;

    this.trainerRequestService.getAll().subscribe({
      next: requests => {
        this.requests = requests;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Trainer requests load error:', err);
        this.errorMessage = 'Greška pri učitavanju zahteva za trenere.';
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  approve(request: TrainerRequest): void {
    this.confirmation.open({
      title: 'Odobravanje zahteva',
      message: `Da li ste sigurni da želite da odobrite korisnika „${request.userFullName}“ kao trenera?`,
      onConfirm: () => this.review(request, true),
    });
  }

  reject(request: TrainerRequest): void {
    this.confirmation.open({
      title: 'Odbijanje zahteva',
      message: `Da li ste sigurni da želite da odbijete zahtev korisnika „${request.userFullName}“?`,
      onConfirm: () => this.review(request, false),
    });
  }

  private review(request: TrainerRequest, approved: boolean): void {
    this.actionId = request.id;
    this.errorMessage = null;
    this.successMessage = null;

    const action = approved
      ? this.trainerRequestService.approve(request.id)
      : this.trainerRequestService.reject(request.id);

    action.subscribe({
      next: updated => {
        this.successMessage = approved
          ? `${updated.userFullName} je odobren kao trener.`
          : `Zahtev korisnika ${updated.userFullName} je odbijen.`;
        this.actionId = null;
        this.loadRequests();
      },
      error: err => {
        console.error('Trainer request review error:', err);
        this.errorMessage = 'Greška pri obradi zahteva.';
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }
}
