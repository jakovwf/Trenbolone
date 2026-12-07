import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatNativeDateModule } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { AvailabilityFacade } from './availability.facade';

@Component({ selector: 'app-availability-page', imports: [CommonModule, FormsModule, MatButtonModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatNativeDateModule, AppAlert], templateUrl: './availability-page.html', styleUrl: './availability-page.css' })
export class AvailabilityPage extends AvailabilityFacade {}
