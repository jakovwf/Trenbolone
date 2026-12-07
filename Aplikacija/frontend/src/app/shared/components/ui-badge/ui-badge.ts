import { Component, input } from '@angular/core';

@Component({
  selector: 'app-ui-badge',
  imports: [],
  templateUrl: './ui-badge.html',
  styleUrl: './ui-badge.css',
})
export class UiBadge {
  variant = input<'success' | 'danger' | 'neutral'>('neutral');
  fullWidth = input<boolean>(false);
}
