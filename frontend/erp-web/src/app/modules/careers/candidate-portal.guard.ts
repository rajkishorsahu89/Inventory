import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { CandidateAuthService } from './candidate-auth.service';

export const candidatePortalGuard: CanActivateFn = (route) => {
  const candidateAuth = inject(CandidateAuthService);
  const router = inject(Router);

  if (candidateAuth.isAuthenticated()) {
    return true;
  }

  return router.createUrlTree(['/careers', route.paramMap.get('orgId'), 'login']);
};
