import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { FaultsFacade } from './faults.facade';

@Component({
  selector: 'app-faults-page',
  imports: [CommonModule, FormsModule, AppAlert],
  templateUrl: './faults-page.html',
  styleUrl: './faults-page.css',
})
export class FaultsPage extends FaultsFacade {}
