import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { ProductsAdminFacade } from './products.facade';

@Component({
  selector: 'app-admin-products-page',
  imports: [CommonModule, FormsModule, AppAlert],
  templateUrl: './products-page.html',
  styleUrl: './products-page.css',
})
export class AdminProductsPage extends ProductsAdminFacade {}
