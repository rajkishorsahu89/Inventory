import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { CustomerAuthService } from './customer-auth.service';

export const customerPortalGuard: CanActivateFn = (route) => {
  const customerAuth = inject(CustomerAuthService);
  const router = inject(Router);

  if (customerAuth.isAuthenticated()) {
    return true;
  }

  return router.createUrlTree(['/customers', route.paramMap.get('orgId'), 'login']);
};
