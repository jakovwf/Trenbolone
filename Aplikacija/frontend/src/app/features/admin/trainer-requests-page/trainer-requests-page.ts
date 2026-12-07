import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { TrainerRequestsAdminFacade } from './trainer-requests.facade';

@Component({
  selector: 'app-admin-trainer-requests-page',
  imports: [CommonModule, FormsModule, AppAlert],
  templateUrl: './trainer-requests-page.html',
  styleUrl: './trainer-requests-page.css',
})
export class AdminTrainerRequestsPage extends TrainerRequestsAdminFacade {}
