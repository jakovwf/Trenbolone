import { inject } from "@angular/core";
import { CanActivateFn, Router, ActivatedRouteSnapshot, RouterStateSnapshot } from "@angular/router";
import { AuthService } from "./auth-service";
import { UserRole } from './models/user.model';

export const roleGuard: CanActivateFn = (route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => {
    const authService = inject(AuthService);
    const router = inject(Router);
    const isLoggedIn = authService.isLoggedIn();
    const currentUser = authService.currentUser();

    if (route.data['isGuest']) {
        if (!isLoggedIn) {
            return true;
        }
        return router.createUrlTree([authService.getDashboardUrl()]);
    }

    if (!isLoggedIn) {
        const returnUrl = state.url || '/cart/delivery';
        const queryParams: Record<string, string> = { returnUrl };

        if (returnUrl.startsWith('/cart')) {
            queryParams['from'] = 'cart';
        }

        return router.createUrlTree(['/auth/login'], { queryParams });
    }

    const expectedRoles = route.data['roles'] as UserRole[];
    if (expectedRoles && (!currentUser?.type || !expectedRoles.includes(currentUser.type))) {
        return router.createUrlTree([authService.getDashboardUrl()]);
    }

    return true;
};
