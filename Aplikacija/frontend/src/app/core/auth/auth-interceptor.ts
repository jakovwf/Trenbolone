import {
  HttpContextToken,
  HttpErrorResponse,
  HttpEvent,
  HttpHandlerFn,
  HttpInterceptorFn,
  HttpRequest,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import {
  BehaviorSubject,
  Observable,
  catchError,
  filter,
  switchMap,
  take,
  throwError,
} from 'rxjs';
import { AuthService } from './auth-service';

let isRefreshing = false;

const hasRetriedRefresh = new HttpContextToken<boolean>(() => false);
const refreshTokenSubject = new BehaviorSubject<RefreshTokenResult | null>(null);

type RefreshTokenResult = {
  accessToken: string | null;
  error: unknown;
};

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (isAuthRequest(req.url)) {
    return next(req);
  }

  const authReq = addAuthHeader(req, authService.accessToken());

  return next(authReq).pipe(
    catchError((error) => {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        if (authReq.context.get(hasRetriedRefresh)) {
          redirectToLogin(authService, router);
          return throwError(() => error);
        }

        return handleUnauthorized(
          authReq.clone({
            context: authReq.context.set(hasRetriedRefresh, true),
          }),
          next,
          authService,
          router
        );
      }

      return throwError(() => error);
    })
  );
};

function handleUnauthorized(
  req: HttpRequest<unknown>,
  next: HttpHandlerFn,
  authService: AuthService,
  router: Router
): Observable<HttpEvent<unknown>> {
  if (isRefreshing) {
    return refreshTokenSubject.pipe(
      filter((result): result is RefreshTokenResult => result !== null),
      take(1),
      switchMap((result) => {
        if (result.error || !result.accessToken) {
          redirectToLogin(authService, router);
          return throwError(() => result.error);
        }

        return next(addAuthHeader(req, result.accessToken));
      })
    );
  }

  isRefreshing = true;
  refreshTokenSubject.next(null);

  return authService.refreshAccessToken().pipe(
    switchMap((response) => {
      isRefreshing = false;

      refreshTokenSubject.next({
        accessToken: response.accessToken,
        error: null,
      });

      return next(addAuthHeader(req, response.accessToken));
    }),
    catchError((error) => {
      isRefreshing = false;

      refreshTokenSubject.next({
        accessToken: null,
        error,
      });

      redirectToLogin(authService, router);

      return throwError(() => error);
    })
  );
}

function addAuthHeader(req: HttpRequest<unknown>, token: string | null) {
  if (!token) {
    return req;
  }

  return req.clone({
    setHeaders: {
      Authorization: `Bearer ${token}`,
    },
  });
}

function isAuthRequest(url: string) {
  const path = new URL(url, window.location.origin).pathname.toLowerCase();

  return (
    path.endsWith('/auth/login') ||
    path.endsWith('/auth/register') ||
    path.endsWith('/auth/refresh')
  );
}

function redirectToLogin(authService: AuthService, router: Router) {
  authService.clearSession();

  if (router.url !== '/auth/login') {
    router.navigate(['/auth/login'], {
      queryParams: {
        returnUrl: router.url,
      },
    });
  }
}
