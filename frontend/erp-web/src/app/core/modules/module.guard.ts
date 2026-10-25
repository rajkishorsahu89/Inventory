import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { EntitledModulesStore } from './entitled-modules.store';

// Usage: add  data: { requiresModule: 'PAYROLL' }  to a route and put
// moduleGuard in canActivate. The shell already hides the nav link, but this
// prevents a direct-URL navigation from rendering a page the org hasn't paid for.
export const moduleGuard: CanActivateFn = async (route) => {
  const moduleCode: string | undefined = route.data?.['requiresModule'];
  if (!moduleCode) return true; // no gate declared — always pass

  const store = inject(EntitledModulesStore);
  const router = inject(Router);

  await store.ensureLoaded();

  const entitled = store.modules().some((m) => m.code === moduleCode);
  if (entitled) return true;

  return router.createUrlTree(['/desktop']);
};
