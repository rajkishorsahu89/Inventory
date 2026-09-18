import { Injectable, signal } from '@angular/core';

// Set by unauthorizedInterceptor the moment any API call 403s with
// { code: 'mfa_setup_required' } (see MfaEnforcementFilter server-side) — read by
// the shell to show a persistent banner, and cleared once the user actually
// finishes MFA setup (SecuritySettingsComponent.confirmEnroll).
@Injectable({ providedIn: 'root' })
export class MfaEnforcementService {
  readonly setupRequired = signal(false);
}
