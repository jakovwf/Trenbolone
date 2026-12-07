import { Component } from '@angular/core';
import { UiCard } from "../../../../../shared/components/ui-card/ui-card";
import { RouterLink } from "@angular/router";

@Component({
  selector: 'app-services-section',
  imports: [UiCard, RouterLink],
  templateUrl: './services-section.html',
  styleUrl: './services-section.css',
})
export class ServicesSection {}
