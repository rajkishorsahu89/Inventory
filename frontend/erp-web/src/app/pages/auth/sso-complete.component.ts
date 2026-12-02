import { Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { UserPermissionsStore } from '../../core/auth/user-permissions.store';

// Landing component for the OAuth2/OIDC SSO callback flow. The backend
// redirects here after exchanging the code for a user identity and issuing a
// JWT: /auth/sso-complete?token=...&orgId=...&orgName=...
// All this component does is store the token and navigate into the shell.
@Component({
  selector: 'app-sso-complete',
  standalone: true,
  template: `
    <div class="flex h-screen items-center justify-center bg-bg text-fg-muted text-sm">
      Signing you in…
    </div>
  `
})
export class SsoCompleteComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  private readonly perms = inject(UserPermissionsStore);

  async ngOnInit(): Promise<void> {
    const params = this.route.snapshot.queryParams;
    const token: string | null = params['token'] ?? null;
    const orgName: string | null = params['orgName'] ?? null;

    if (!token) {
      this.router.navigate(['/login'], { queryParams: { ssoError: 'missing_token' } });
      return;
    }

    this.auth.setToken(token);
    if (orgName) this.auth.setOrganisationName(decodeURIComponent(orgName));

    this.perms.invalidate();
    await this.perms.ensureLoaded();

    if (this.perms.isKioskOnly()) {
      this.router.navigate(['/kiosk/face-attendance']);
    } else {
      this.router.navigate(['/desktop']);
    }
  }
}
