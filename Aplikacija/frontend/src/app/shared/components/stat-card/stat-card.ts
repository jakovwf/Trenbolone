import { Component, input } from '@angular/core';
import { UiCard } from "../ui-card/ui-card";

@Component({
  selector: 'app-stat-card',
  imports: [UiCard],
  templateUrl: './stat-card.html',
  styleUrl: './stat-card.css',
})
export class StatCard {
  label = input.required<string>();
  value = input.required<string | number>();
}
