import { Component, OnInit, inject } from '@angular/core';
import { Router } from '@angular/router';
import { MembershipService } from '../../../../shop/data-access/membership.api';
import { CartService } from '../../../../cart/data-access/cart.store';
import { SubscriptionCard } from './subscription-card/subscription-card';
import { SubscriptionSkeletonCard } from './subscription-skeleton-card/subscription-skeleton-card';
import { Membership } from '../../../../shop/models/membership.model';
import { AuthService } from '../../../../../core/auth/auth-service';
import { ToastService } from '../../../../../shared/services/toast.service';

@Component({
  selector: 'app-pricing-section',
  imports: [SubscriptionCard, SubscriptionSkeletonCard],
  templateUrl: './pricing-section.html',
  styleUrl: './pricing-section.css',
})
export class PricingSection implements OnInit {
  private readonly membershipService = inject(MembershipService);
  private readonly cartService = inject(CartService);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  private readonly toastService = inject(ToastService);

  memberships: Membership[] = [];
  isLoading = false;
  errorMessage: string | null = null;
  skeletonItems = Array.from({ length: 4 });

  ngOnInit(): void {
    this.loadMemberships();
  }

  loadMemberships(): void {
    this.isLoading = true;
    this.errorMessage = null;

    this.membershipService.getAll().subscribe({
      next: memberships => {
        this.memberships = memberships
          .filter(membership => membership.isActive)
          .sort((a, b) => a.durationDays - b.durationDays);
        this.isLoading = false;
      },
      error: err => {
        console.error('Membership load error:', err);
        this.errorMessage = 'Cenovnik trenutno nije dostupan.';
        this.isLoading = false;
      },
    });
  }

  isPopular(membership: Membership): boolean {
    return membership.durationDays === 90 || membership.name.toLowerCase().includes('tromese');
  }

  formatPrice(price: number): string {
    return new Intl.NumberFormat('sr-RS').format(price);
  }

  chooseMembership(membership: Membership): void {
    if (!membership || !membership.isActive) return;

    if (!this.authService.canPurchaseMembership()) {
      this.toastService.error('Treneri, radnici i administratori ne mogu da kupe članarinu.');
      return;
    }

    this.cartService.startBuyNow({
      id: membership.id,
      type: 'membership',
      name: membership.name,
      price: membership.price,
      stockQuantity: 1,
      imageUrl: this.membershipService.getImageUrl(membership)
    });

    this.router.navigate(['/cart/delivery']);
  }
}
