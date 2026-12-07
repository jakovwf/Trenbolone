import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TrainerProfile } from '../../../../training/data-access/training.api';

@Component({
  selector: 'app-trainer-card',
  imports: [RouterLink],
  templateUrl: './trainer-card.html',
  styleUrl: './trainer-card.css',
})
export class TrainerCard {
  trainer = input.required<TrainerProfile>();

  initials(): string {
    return (this.trainer().trainerFullName ?? 'T')
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map(part => part[0])
      .join('')
      .toUpperCase();
  }
}
