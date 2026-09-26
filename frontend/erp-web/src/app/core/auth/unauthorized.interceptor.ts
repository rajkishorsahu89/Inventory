import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { CandidateAuthService } from '../../modules/careers/candidate-auth.service';
import { AuthService } from './auth.service';
import { MfaEnforcementService } from './mfa-enforcement.service';
import { PasswordChangeEnforcementService } from './password-change-enforcement.service';

const CANDIDATE_PORTAL_PATH = '/api/candidate-portal/';
const SECURITY_SETTINGS_PATH = '/account/security';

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
  const mfaEnforcement = inject(MfaEnforcementService);
  const passwordChangeEnforcement = inject(PasswordChangeEnforcementService);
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
      } else if (error?.status === 403 && error?.error?.code === 'mfa_setup_required') {
        // Still authenticated, just missing a required step — send them to set it
        // up rather than logging out (unlike the 401 branch above). The Security
        // page's own calls (MeController/AccountController) are exempt server-side
        // so this doesn't loop.
        mfaEnforcement.setupRequired.set(true);
        if (!router.url.startsWith(SECURITY_SETTINGS_PATH)) {
          router.navigate([SECURITY_SETTINGS_PATH]);
        }
      } else if (error?.status === 403 && error?.error?.code === 'password_change_required') {
        // Same shape as the mfa_setup_required branch above — a temporary
        // password (HR's employee-invite flow) has to be replaced before
        // anything else works.
        passwordChangeEnforcement.changeRequired.set(true);
        if (!router.url.startsWith(SECURITY_SETTINGS_PATH)) {
          router.navigate([SECURITY_SETTINGS_PATH]);
        }
      }
      return throwError(() => error);
    })
  );
};
