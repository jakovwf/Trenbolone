import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { MembershipsAdminFacade } from './memberships.facade';

@Component({
  selector: 'app-admin-memberships-page',
  imports: [CommonModule, FormsModule, AppAlert],
  templateUrl: './memberships-page.html',
  styleUrl: './memberships-page.css',
})
export class AdminMembershipsPage extends MembershipsAdminFacade {}
