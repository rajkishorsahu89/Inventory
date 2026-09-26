import { Injectable, signal } from '@angular/core';

// Set by unauthorizedInterceptor the moment any API call 403s with
// { code: 'password_change_required' } (see PasswordChangeEnforcementFilter
// server-side) — read by the Security page to show a notice, and cleared once
// the user actually changes their password (SecuritySettingsComponent.changePassword).
@Injectable({ providedIn: 'root' })
export class PasswordChangeEnforcementService {
  readonly changeRequired = signal(false);
}
