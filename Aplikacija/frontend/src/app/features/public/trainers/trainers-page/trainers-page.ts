import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TrainerProfile, TrainingService } from '../../../training/data-access/training.api';
import { TrainerCard } from './trainer-card/trainer-card';
import { TrainerSkeletonCard } from './trainer-skeleton-card/trainer-skeleton-card';
import { AppAlert } from '../../../../shared/components/app-alert/app-alert';

@Component({
  selector: 'app-trainers-page',
  imports: [CommonModule, FormsModule, TrainerCard, TrainerSkeletonCard, AppAlert],
  templateUrl: './trainers-page.html',
  styleUrl: './trainers-page.css',
})
export class TrainersPage implements OnInit {
  private readonly trainingService = inject(TrainingService);
  private readonly cdr = inject(ChangeDetectorRef);

  trainers: TrainerProfile[] = [];
  searchTerm = '';
  statusFilter = '';
  specializationFilter = '';
  sortOption = 'name-asc';
  isLoading = false;
  errorMessage: string | null = null;
  skeletonItems = Array.from({ length: 6 });

  get specializations(): string[] {
    return Array.from(
      new Set(this.trainers.flatMap(trainer => trainer.specializations))
    ).sort((a, b) => a.localeCompare(b));
  }

  get filteredTrainers(): TrainerProfile[] {
    const search = this.searchTerm.trim().toLowerCase();

    return this.trainers
      .filter(trainer => {
        const fullName = trainer.trainerFullName?.toLowerCase() ?? '';
        const bio = trainer.bio?.toLowerCase() ?? '';
        const specializations = trainer.specializations.map(item => item.toLowerCase());

        const matchesSearch =
          !search ||
          fullName.includes(search) ||
          bio.includes(search) ||
          specializations.some(item => item.includes(search));
        const matchesStatus =
          !this.statusFilter ||
          (this.statusFilter === 'online' ? trainer.isOnline : !trainer.isOnline);
        const matchesSpecialization =
          !this.specializationFilter ||
          trainer.specializations.includes(this.specializationFilter);

        return matchesSearch && matchesStatus && matchesSpecialization;
      })
      .sort((a, b) => {
        if (this.sortOption === 'name-desc') {
          return (b.trainerFullName ?? '').localeCompare(a.trainerFullName ?? '');
        }

        if (this.sortOption === 'online-desc') {
          return Number(b.isOnline) - Number(a.isOnline);
        }

        return (a.trainerFullName ?? '').localeCompare(b.trainerFullName ?? '');
      });
  }

  ngOnInit(): void {
    this.loadTrainers();
  }

  loadTrainers(): void {
    this.isLoading = true;
    this.errorMessage = null;

    this.trainingService.getTrainers().subscribe({
      next: trainers => {
        this.trainers = trainers;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: err => {
        console.error('Trainer load error:', err);
        this.errorMessage = 'Greška pri učitavanju trenera.';
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

}
