import { inject, Injectable, Signal, signal } from '@angular/core';
import { User, UserRole } from './models/user.model';
import { finalize, tap } from 'rxjs';
import { AuthResponse } from './models/auth.models';
import { UserCreate } from './models/user-create.model';
import { AuthApi } from './auth-api';
import { CartService } from '../../features/cart/data-access/cart.store';

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly api = inject(AuthApi);
  private readonly cartService = inject(CartService);

  accessToken = signal<string | null>(localStorage.getItem('accessToken'));

  currentUser = signal<User | null>(
    JSON.parse(localStorage.getItem('currentUser') ?? 'null')
  );

  isLoggedIn() {
    return !!this.accessToken();
  }

  hasRole(role: UserRole) {
    return this.currentUser()?.type === role;
  }

  canPurchaseMembership(): boolean {
    const role = this.currentUser()?.type;
    return role !== 'Admin' && role !== 'Trener' && role !== 'Radnik';
  }

  login(usernameOrEmail: string, password: string) {
    return this.api.login(usernameOrEmail, password).pipe(
      tap(response => {
        this.setSession(response);
      })
    );
  }

  logout() {
    return this.api.logout().pipe(
      finalize(() => {
        this.clearSession();
      })
    );
  }

  register(newUser: UserCreate) {
    return this.api.register(newUser).pipe(
      tap(response => {
        this.setSession(response);
      })
    );
  }

  refreshAccessToken() {
    return this.api.refreshAccessToken().pipe(
      tap(response => {
        localStorage.setItem('accessToken', response.accessToken);
        this.accessToken.set(response.accessToken);
      })
    );
  }

  clearSession() {
    localStorage.removeItem('accessToken');
    this.accessToken.set(null);

    localStorage.removeItem('currentUser');
    this.currentUser.set(null);
  }

  private setSession(response: AuthResponse) {
    localStorage.setItem('accessToken', response.accessToken);
    this.accessToken.set(response.accessToken);

    localStorage.setItem('currentUser', JSON.stringify(response.user));
    this.currentUser.set(response.user);

    if (!this.canPurchaseMembership()) {
      this.cartService.clearMemberships();
    }
  }

  getDashboardUrl(): string {
    const role = this.currentUser()?.type;

    if (role === 'Admin') return '/admin/dashboard';
    if (role === 'Trener') return '/trainer/dashboard';
    if (role === 'Radnik') return '/staff/dashboard';

    return '/app/dashboard';
  }

  getCurrentUser(): Signal<User | null> {
    return this.currentUser;
  }

  updateCurrentUser(user: User | null | undefined) {
    if (!user) return;

    localStorage.setItem('currentUser', JSON.stringify(user));
    this.currentUser.set(user);
  }

  refreshCurrentUser() {
    const userId = this.currentUser()?.id;

    if (!userId) {
      throw new Error('Current user is not available.');
    }

    return this.api.getUser(userId).pipe(
      tap(user => this.updateCurrentUser(user))
    );
  }
}
