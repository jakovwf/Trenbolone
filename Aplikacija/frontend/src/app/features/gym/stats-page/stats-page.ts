import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { BaseChartDirective } from 'ng2-charts';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { StatsFacade } from './stats.facade';

@Component({
  selector: 'app-stats-page',
  imports: [BaseChartDirective, CommonModule, AppAlert],
  templateUrl: './stats-page.html',
  styleUrl: './stats-page.css',
})
export class StatsPage extends StatsFacade {}
