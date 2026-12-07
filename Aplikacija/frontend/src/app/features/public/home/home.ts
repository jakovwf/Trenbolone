import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TrainingService, TrainerProfile } from '../../training/data-access/training.api';
import { UiButton } from '../../../shared/components/ui-button/ui-button';
import { ServicesSection } from './components/services-section/services-section';
import { PricingSection } from './components/pricing-section/pricing-section';
import { LocationSection } from './components/location-section/location-section';
import { GymSettings, GymSettingsService } from '../../gym/data-access/gym-settings.api';

@Component({
  selector: 'app-home',
  imports: [UiButton, ServicesSection, PricingSection, LocationSection, RouterLink],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home implements OnInit {
  private readonly trainingService = inject(TrainingService);
  private readonly gymSettingsService = inject(GymSettingsService);

  featuredTrainers: TrainerProfile[] = [];
  gymSettings: GymSettings | null = null;

  ngOnInit(): void {
    this.gymSettingsService.get().subscribe({
      next: settings => {
        this.gymSettings = settings;
      },
      error: err => {
        console.error('Gym settings load error:', err);
        this.gymSettings = null;
      },
    });

    this.trainingService.getTrainers().subscribe({
      next: trainers => {
        const priority = [164, 158, 9];
        const filtered = trainers.filter(trainer => trainer.trainerFullName || trainer.username);
        this.featuredTrainers = priority
          .map(id => filtered.find(t => t.userId === id))
          .filter((t): t is TrainerProfile => !!t);
      },
      error: err => {
        console.error('Featured trainers load error:', err);
        this.featuredTrainers = [];
      },
    });
  }

  initials(trainer: TrainerProfile): string {
    return (trainer.trainerFullName ?? trainer.username ?? 'T')
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map(part => part[0])
      .join('')
      .toUpperCase();
  }
}
