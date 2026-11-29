import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SupplierAuthService } from './supplier-auth.service';

export const supplierPortalGuard: CanActivateFn = () => {
  const supplierAuth = inject(SupplierAuthService);
  const router = inject(Router);

  if (supplierAuth.isAuthenticated()) {
    return true;
  }

  return router.createUrlTree(['/supplier-portal']);
};
