import { Component, Input, OnChanges, inject } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { GymSettings } from '../../../../gym/data-access/gym-settings.api';

@Component({
  selector: 'app-location-section',
  imports: [],
  templateUrl: './location-section.html',
  styleUrl: './location-section.css',
})
export class LocationSection implements OnChanges {
  private readonly sanitizer = inject(DomSanitizer);

  @Input() settings: GymSettings | null = null;
  safeMapUrl: SafeResourceUrl | null = null;

  ngOnChanges(): void {
    this.safeMapUrl = this.settings?.mapEmbedUrl
      ? this.sanitizer.bypassSecurityTrustResourceUrl(this.settings.mapEmbedUrl)
      : null;
  }
}
