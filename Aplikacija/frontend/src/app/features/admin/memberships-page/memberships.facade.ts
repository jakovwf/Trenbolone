import { ChangeDetectorRef, DOCUMENT, Inject, Injectable, OnInit } from '@angular/core';
import {
  AdminMembership,
  AdminMembershipService,
  MembershipFormValue,
} from '../data-access/admin-membership.api';
import { ConfirmationDialogService } from '../../../shared/services/confirmation-dialog.service';

@Injectable()
export class MembershipsAdminFacade implements OnInit {
  memberships: AdminMembership[] = [];
  selectedMembership: AdminMembership | null = null;
  membershipForm: MembershipFormValue = this.emptyForm();
  isLoading = false;
  actionId: number | null = null;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  constructor(
    private membershipService: AdminMembershipService,
    private cdr: ChangeDetectorRef,
    @Inject(DOCUMENT) private document: Document,
    private confirmation: ConfirmationDialogService
  ) {}

  ngOnInit(): void {
    this.loadMemberships();
  }

  get activeCount(): number {
    return this.memberships.filter(membership => membership.isActive).length;
  }

  get averagePrice(): number {
    if (this.memberships.length === 0) {
      return 0;
    }

    return this.memberships.reduce((sum, membership) => sum + membership.price, 0) / this.memberships.length;
  }

  loadMemberships(clearMessages = true): void {
    this.isLoading = true;
    this.errorMessage = null;
    if (clearMessages) this.successMessage = null;
    this.cdr.detectChanges();

    this.membershipService.getAll().subscribe({
      next: memberships => {
        this.memberships = memberships;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Memberships load error:', err);
        this.errorMessage = 'Greška pri učitavanju članarina.';
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  selectMembership(membership: AdminMembership): void {
    this.selectedMembership = membership;
    this.membershipForm = {
      name: membership.name,
      durationDays: membership.durationDays,
      price: membership.price,
      description: membership.description,
      isActive: membership.isActive,
    };
    this.scrollToCard('membership-form-card');
  }

  private scrollToCard(id: string): void {
    setTimeout(() => this.document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'nearest' }));
  }

  newMembership(): void {
    this.selectedMembership = null;
    this.membershipForm = this.emptyForm();
  }

  saveMembership(): void {
    this.errorMessage = null;
    this.successMessage = null;
    this.actionId = this.selectedMembership?.id ?? 0;
    this.cdr.detectChanges();

    const request = this.selectedMembership
      ? this.membershipService.update(this.selectedMembership.id, this.membershipForm)
      : this.membershipService.create(this.membershipForm);

    request.subscribe({
      next: membership => {
        this.successMessage = this.selectedMembership
          ? `Članarina ${membership.name} je ažurirana.`
          : `Članarina ${membership.name} je dodata.`;
        this.newMembership();
        this.actionId = null;
        this.loadMemberships(false);
        this.scrollToPageTop();
      },
      error: err => {
        console.error('Membership save error:', err);
        this.errorMessage = 'Greška pri čuvanju članarine.';
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }

  private scrollToPageTop(): void {
    setTimeout(() => this.document.getElementById('memberships-page-top')?.scrollIntoView({ behavior: 'smooth', block: 'start' }));
  }

  toggleMembership(membership: AdminMembership): void {
    this.actionId = membership.id;
    this.membershipService.toggleActive(membership.id).subscribe({
      next: updated => {
        this.successMessage = `Članarina ${updated.name} je ${updated.isActive ? 'aktivirana' : 'deaktivirana'}.`;
        this.actionId = null;
        this.loadMemberships(false);
      },
      error: err => {
        console.error('Membership toggle error:', err);
        this.errorMessage = 'Greška pri promeni statusa članarine.';
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }

  requestToggleMembership(membership: AdminMembership): void {
    if (!membership.isActive) {
      this.toggleMembership(membership);
      return;
    }

    this.confirmation.open({
      title: 'Deaktivacija članarine',
      message: `Da li ste sigurni da želite da deaktivirate članarinu „${membership.name}“?`,
      onConfirm: () => this.toggleMembership(membership),
    });
  }

  deleteMembership(membership: AdminMembership): void {
    this.actionId = membership.id;
    this.membershipService.delete(membership.id).subscribe({
      next: () => {
        this.successMessage = `Članarina ${membership.name} je obrisana.`;
        if (this.selectedMembership?.id === membership.id) {
          this.newMembership();
        }
        this.actionId = null;
        this.loadMemberships(false);
      },
      error: err => {
        console.error('Membership delete error:', err);
        this.errorMessage = 'Greška pri brisanju članarine.';
        this.actionId = null;
        this.cdr.detectChanges();
      },
    });
  }

  requestDeleteMembership(membership: AdminMembership): void {
    this.confirmation.open({
      title: 'Brisanje članarine',
      message: `Da li ste sigurni da želite da obrišete članarinu „${membership.name}“?`,
      onConfirm: () => this.deleteMembership(membership),
    });
  }

  formatMoney(value: number): string {
    return new Intl.NumberFormat('sr-Latn-RS', {
      style: 'currency',
      currency: 'RSD',
      maximumFractionDigits: 0,
    }).format(value);
  }

  private emptyForm(): MembershipFormValue {
    return {
      name: '',
      durationDays: 30,
      price: 0,
      description: '',
      isActive: true,
    };
  }
}
