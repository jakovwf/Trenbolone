import { Component, input, output } from '@angular/core';
import { User } from '../../../../core/auth/models/user.model';

@Component({
  selector: 'app-profile-view',
  templateUrl: './profile-view.html',
  styleUrl: './profile-view.css',
})
export class ProfileView {
  user = input.required<User>();
  edit = output<void>();
}

