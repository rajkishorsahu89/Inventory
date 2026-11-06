import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { UserPermissionsStore } from './user-permissions.store';

// Usage: add  data: { requiresPermission: 'Employee.View' }  to a route and put
// permissionGuard in canActivate. The shell already hides the nav link, but this
// prevents a direct-URL navigation from reaching a page the user lacks permission for.
export const permissionGuard: CanActivateFn = async (route) => {
  const permCode: string | undefined = route.data?.['requiresPermission'];
  if (!permCode) return true;

  const store = inject(UserPermissionsStore);
  const router = inject(Router);

  await store.ensureLoaded();

  if (store.hasAny([permCode])) return true;
  return router.createUrlTree(['/desktop']);
};
