import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AppAlert } from '../../../../shared/components/app-alert/app-alert';
import { TrainerProfileFacade } from './trainer-profile.facade';

@Component({ selector: 'app-trainer-profile-page', imports: [CommonModule, RouterLink, AppAlert], templateUrl: './trainer-profile-page.html', styleUrl: './trainer-profile-page.css' })
export class TrainerProfilePage extends TrainerProfileFacade {}
