import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { CandidateAuthService } from '../../modules/careers/candidate-auth.service';
import { AuthService } from './auth.service';

const CANDIDATE_PORTAL_PATH = '/api/candidate-portal/';

// 401 means the token itself is invalid/expired — clear it and send the user back
// to sign up (there's no "log back in" flow yet; real login arrives with Entra
// External ID, §6.6, deferred). 403 is left alone here — that means "authenticated
// but not entitled," which is a page-level concern (§3.4), not a session problem.
//
// A candidate-portal 401 must never trigger any of that: it means the candidate's
// own magic-link session expired, which has nothing to do with whatever org-user
// session might also be open in this browser (a staff member previewing their own
// careers page, say). Just clear the candidate token and let the calling
// component's own error handling re-prompt sign-in — this interceptor doesn't
// reliably know which org's careers page to send them back to.
export const unauthorizedInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const candidateAuth = inject(CandidateAuthService);
  const router = inject(Router);

  return next(req).pipe(
    catchError((error) => {
      if (error?.status === 401) {
        if (req.url.includes(CANDIDATE_PORTAL_PATH)) {
          candidateAuth.logout();
        } else {
          auth.logout();
          router.navigate(['/signup']);
        }
      }
      return throwError(() => error);
    })
  );
};
