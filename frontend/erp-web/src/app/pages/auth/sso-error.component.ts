import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

@Component({
  selector: 'app-sso-error',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="flex h-screen flex-col items-center justify-center gap-4 bg-bg text-fg p-6 text-center">
      <div class="text-4xl">⚠️</div>
      <h1 class="text-lg font-semibold">SSO sign-in failed</h1>
      <p class="text-sm text-fg-muted max-w-sm">
        @switch (reason) {
          @case ('user_not_found') { Your account was not found in this organisation. Contact your administrator. }
          @case ('sso_not_configured') { SSO is not configured for your organisation. }
          @case ('token_exchange_failed') { Could not complete sign-in with the provider. Try again. }
          @default { An unexpected error occurred. Try signing in again. }
        }
      </p>
      <a routerLink="/login" class="mt-2 text-sm font-medium text-primary hover:underline">Back to login</a>
    </div>
  `
})
export class SsoErrorComponent {
  private readonly route = inject(ActivatedRoute);
  protected readonly reason = this.route.snapshot.queryParams['reason'] ?? 'unknown';
}
