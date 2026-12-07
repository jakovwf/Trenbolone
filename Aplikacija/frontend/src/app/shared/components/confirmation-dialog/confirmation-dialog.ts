import { Component, HostListener, inject } from '@angular/core';
import { ConfirmationDialogService } from '../../services/confirmation-dialog.service';

@Component({
  selector: 'app-confirmation-dialog',
  templateUrl: './confirmation-dialog.html',
  styleUrl: './confirmation-dialog.css',
})
export class ConfirmationDialog {
  readonly confirmation = inject(ConfirmationDialogService);

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.confirmation.cancel();
  }
}
