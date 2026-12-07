import { Component, input } from '@angular/core';

export type AppAlertType = 'error' | 'success' | 'warning' | 'info';

@Component({
  selector: 'app-alert',
  imports: [],
  templateUrl: './app-alert.html',
  styleUrl: './app-alert.css',
})
export class AppAlert {
  type = input<AppAlertType>('info');
  message = input<string | null | undefined>(null);
  title = input<string | null | undefined>(null);

  iconClass(): string {
    const icons: Record<AppAlertType, string> = {
      error: 'bi bi-x-circle',
      success: 'bi bi-check-circle',
      warning: 'bi bi-exclamation-triangle',
      info: 'bi bi-info-circle',
    };

    return icons[this.type()];
  }
}
