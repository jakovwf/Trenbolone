import { Component, OnDestroy, input, output } from '@angular/core';

@Component({
  selector: 'app-profile-photo-editor',
  imports: [],
  templateUrl: './profile-photo-editor.html',
  styleUrl: './profile-photo-editor.css',
})
export class ProfilePhotoEditor implements OnDestroy {
  imageUrl = input<string | null | undefined>(null);
  isUploading = input(false);
  imageSelected = output<File>();

  previewUrl: string | null = null;

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];

    if (!file) {
      return;
    }

    if (this.previewUrl) {
      URL.revokeObjectURL(this.previewUrl);
    }

    this.previewUrl = URL.createObjectURL(file);
    this.imageSelected.emit(file);
    input.value = '';
  }

  currentImage(): string | null {
    return this.previewUrl ?? this.imageUrl() ?? null;
  }

  ngOnDestroy(): void {
    if (this.previewUrl) {
      URL.revokeObjectURL(this.previewUrl);
    }
  }
}

