import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AppAlert } from '../../../shared/components/app-alert/app-alert';
import { ManageOrdersFacade } from './orders.facade';

@Component({
  selector: 'app-admin-orders-page',
  imports: [CommonModule, FormsModule, AppAlert],
  templateUrl: './orders-page.html',
  styleUrl: './orders-page.css',
})
export class OrdersPage extends ManageOrdersFacade {}
