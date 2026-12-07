import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { WorkersAdminFacade } from './workers.facade';

@Component({
  selector: 'app-workers-page',
  imports: [CommonModule, FormsModule, AppAlert],
  templateUrl: './workers-page.html',
  styleUrl: './workers-page.css',
})
export class WorkersPage extends WorkersAdminFacade {}
