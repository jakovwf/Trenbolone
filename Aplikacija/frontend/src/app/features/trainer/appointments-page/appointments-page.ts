import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { AppointmentsFacade } from './appointments.facade';

@Component({ selector: 'app-appointments-page', imports: [CommonModule, AppAlert], templateUrl: './appointments-page.html', styleUrl: './appointments-page.css' })
export class AppointmentsPage extends AppointmentsFacade {}
