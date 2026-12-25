import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';

import { appEnvironment } from '../config/app-environment';
import { AuthRefreshService } from '../auth/auth-refresh.service';
import { AuthSessionService } from '../auth/auth-session.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const session = inject(AuthSessionService);
  const refreshService = inject(AuthRefreshService);
  const token = session.accessToken();
  const isApiRequest = request.url.startsWith(`${appEnvironment.apiBaseUrl}/`);
  // A 401 from these is about the details that were sent, not about an expired session.
  const isSignInRequest = /\/Account\/(refresh-token|login|register)$/.test(request.url);

  if (!isApiRequest || !token) {
    return next(request);
  }

  const authenticatedRequest = request.clone({
    setHeaders: { Authorization: `Bearer ${token}` },
  });

  return next(authenticatedRequest).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401 || isSignInRequest) {
        return throwError(() => error);
      }

      return refreshService.refresh().pipe(
        catchError((refreshError: unknown) => {
          if (isRejected(refreshError)) session.clearSession();
          return throwError(() => refreshError);
        }),
        switchMap((user) =>
          next(
            request.clone({
              setHeaders: { Authorization: `Bearer ${user.token}` },
            }),
          ),
        ),
      );
    }),
  );
};

/** A lost connection or a busy server says nothing about the session, so the student stays signed in. */
function isRejected(error: unknown): boolean {
  if (!(error instanceof HttpErrorResponse)) return true;
  return error.status >= 400 && error.status < 500 && ![408, 429].includes(error.status);
}
