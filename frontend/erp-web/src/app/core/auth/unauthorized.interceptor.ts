import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

// 401 means the token itself is invalid/expired — clear it and send the user back
// to sign up (there's no "log back in" flow yet; real login arrives with Entra
// External ID, §6.6, deferred). 403 is left alone here — that means "authenticated
// but not entitled," which is a page-level concern (§3.4), not a session problem.
export const unauthorizedInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return next(req).pipe(
    catchError((error) => {
      if (error?.status === 401) {
        auth.logout();
        router.navigate(['/signup']);
      }
      return throwError(() => error);
    })
  );
};
