import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { UserPermissionsStore } from './user-permissions.store';
import { ToastService } from '../toast/toast.service';

export const permissionGuard: CanActivateFn = async (route) => {
  const raw: string | string[] | undefined = route.data?.['requiresPermission'];
  if (!raw) return true;
  const permCodes = Array.isArray(raw) ? raw : [raw];

  const store = inject(UserPermissionsStore);
  const router = inject(Router);
  const toast = inject(ToastService);

  await store.ensureLoaded();

  if (store.hasAny(permCodes)) return true;

  const redirectTo: string = route.data?.['redirectTo'] ?? '/desktop';
  toast.error("You don't have access to this page.");
  return router.createUrlTree([redirectTo]);
};
