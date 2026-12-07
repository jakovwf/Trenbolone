import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { UserTrainingsFacade } from './user-trainings.facade';

@Component({ selector: 'app-trainings-page', imports: [CommonModule, RouterLink, AppAlert], templateUrl: './trainings-page.html', styleUrl: './trainings-page.css' })
export class TrainingsPage extends UserTrainingsFacade {}
