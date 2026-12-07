import { Component, inject, signal } from '@angular/core';
import { MembershipService } from '../data-access/membership.api';
import { MembershipShopCard } from "./membership-shop-card/membership-shop-card";
import { MembershipShopSkeletonCard } from './membership-shop-skeleton-card/membership-shop-skeleton-card';
import { Membership } from '../models/membership.model';
import { CartService } from '../../cart/data-access/cart.store';
import { ToastService } from '../../../shared/services/toast.service';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/auth/auth-service';

@Component({
  selector: 'app-memberships-shop',
  imports: [MembershipShopCard, MembershipShopSkeletonCard],
  templateUrl: './memberships-shop.html',
  styleUrl: './memberships-shop.css',
})
export class MembershipsShop {
  membershipService = inject(MembershipService);
  private readonly cartService = inject(CartService);
  private readonly toastService = inject(ToastService);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);

  memberships = signal<Membership[]>([]);
  error = signal<boolean>(false);

  isLoading = signal(false);
  skeletonItems = Array.from({ length: 4 });

  constructor(){
    this.isLoading.set(true);
    this.membershipService.getAll().subscribe({
    next: response =>{ 
      this.memberships.set(response);
      this.error.set(false); 
      this.isLoading.set(false);
    },
    error: error =>{
      this.error.set(true);
      this.isLoading.set(false);
      console.error('Greska pri ucitavlajnu clanarina');
    }
    });
  }

  addToCart(membership: Membership): void {
    if (!this.authService.canPurchaseMembership()) {
      this.toastService.error('Treneri, radnici i administratori ne mogu da kupe članarinu.');
      return;
    }

    if (!membership.isActive) {
      this.toastService.error('Ovu članarinu trenutno nije moguće dodati u korpu.');
      return;
    }

    const existing = this.cartService.cartItems().filter(item => item.type === 'membership');
    if (existing.some(item => item.id === membership.id)) {
      this.toastService.error('Članarina je vec u korpi.');
      return;
    }

    existing.forEach(item => this.cartService.removeItem(item.id, item.type));
    if (!this.cartService.addItem(this.toCartItem(membership))) return;

    existing.length > 0
      ? this.toastService.success('Prethodna članarina je zamenjena novom.', `${membership.name} članarina`)
      : this.toastService.success('Dodato u korpu', membership.name + ' članarina');
  }

  buyNow(membership: Membership): void {
    if (!this.authService.canPurchaseMembership()) {
      this.toastService.error('Treneri, radnici i administratori ne mogu da kupe članarinu.');
      return;
    }

    if (!membership.isActive) return;
    this.cartService.startBuyNow(this.toCartItem(membership));
    void this.router.navigate(['/cart/delivery']);
  }

  private toCartItem(membership: Membership) {
    return { id: membership.id, type: 'membership' as const, name: membership.name, price: membership.price, stockQuantity: 1, imageUrl: this.membershipService.getImageUrl(membership) };
  }
}
