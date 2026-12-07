import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { GymSettingsFacade } from './gym-settings.facade';

@Component({
  selector: 'app-gym-settings-page',
  imports: [CommonModule, FormsModule, AppAlert],
  templateUrl: './gym-settings-page.html',
  styleUrl: './gym-settings-page.css',
  providers: [GymSettingsFacade],
})
export class GymSettingsPage extends GymSettingsFacade {}
