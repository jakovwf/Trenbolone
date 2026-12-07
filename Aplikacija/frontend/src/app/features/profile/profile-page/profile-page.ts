import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { ProfileEditForm } from '../components/profile-edit-form/profile-edit-form';
import { ProfilePhotoEditor } from '../components/profile-photo-editor/profile-photo-editor';
import { ProfileView } from '../components/profile-view/profile-view';
import { ProfileFacade } from './profile.facade';

@Component({ selector: 'app-profile-page', imports: [CommonModule, FormsModule, ProfileView, ProfileEditForm, ProfilePhotoEditor, AppAlert], templateUrl: './profile-page.html', styleUrl: './profile-page.css' })
export class ProfilePage extends ProfileFacade {}
