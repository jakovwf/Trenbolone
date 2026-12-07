import { Injectable, signal } from '@angular/core';

export interface ConfirmationDialogOptions {
  title?: string;
  message: string;
  confirmText?: string;
  onConfirm: () => void;
}

@Injectable({ providedIn: 'root' })
export class ConfirmationDialogService {
  readonly dialog = signal<ConfirmationDialogOptions | null>(null);

  open(options: ConfirmationDialogOptions): void {
    this.dialog.set(options);
  }

  cancel(): void {
    this.dialog.set(null);
  }

  confirm(): void {
    const current = this.dialog();
    if (!current) return;

    this.dialog.set(null);
    current.onConfirm();
  }
}
