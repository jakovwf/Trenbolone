import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { TrainerDashboardFacade } from './trainer-dashboard.facade';
import { AccessQr } from '../../profile/components/access-qr/access-qr';

@Component({ selector: 'app-trainer-dashboard', imports: [CommonModule, RouterLink, AppAlert, AccessQr], templateUrl: './dashboard.html', styleUrl: './dashboard.css' })
export class TrainerDashboard extends TrainerDashboardFacade {}
