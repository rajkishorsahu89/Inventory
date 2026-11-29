import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { IconComponent } from '../../shared/components/icon.component';
import { SupplierAuthService } from './supplier-auth.service';

@Component({
  selector: 'app-supplier-portal-login-verify',
  standalone: true,
  imports: [IconComponent],
  template: `
    <div class="min-h-screen flex items-center justify-center bg-surface-muted px-4">
      <div class="text-center space-y-4">
        @if (verifying()) {
          <div class="size-12 rounded-full bg-accent-bg text-accent flex items-center justify-center mx-auto animate-spin">
            <app-icon name="refresh" [size]="6" />
          </div>
          <p class="text-fg-muted text-[13px]">Verifying your sign-in link…</p>
        } @else if (error()) {
          <div class="size-12 rounded-full bg-danger-bg text-danger flex items-center justify-center mx-auto">
            <app-icon name="x-circle" [size]="6" />
          </div>
          <p class="font-medium text-fg">Sign-in link invalid</p>
          <p class="text-[13px] text-fg-muted">{{ error() }}</p>
          <a [href]="loginUrl" class="text-[13px] text-primary underline">Request a new link</a>
        }
      </div>
    </div>
  `,
})
export class SupplierPortalLoginVerifyComponent implements OnInit {
  private readonly supplierAuth = inject(SupplierAuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;
  readonly loginUrl = `/suppliers/${this.organisationId}/login`;

  verifying = signal(true);
  error = signal('');

  async ngOnInit(): Promise<void> {
    const token = this.route.snapshot.queryParamMap.get('token');
    if (!token) {
      this.verifying.set(false);
      this.error.set('No sign-in token found in this link.');
      return;
    }

    try {
      const orgSlug = await this.supplierAuth.verifyLoginToken(this.organisationId, token);
      await this.router.navigate(['/suppliers', orgSlug, 'portal']);
    } catch {
      this.verifying.set(false);
      this.error.set('This sign-in link is invalid or has expired. Please request a new one.');
    }
  }
}
