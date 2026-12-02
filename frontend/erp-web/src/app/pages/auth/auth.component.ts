import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { HttpClient } from '@angular/common/http';
import { AuthService } from '../../core/auth/auth.service';
import { UserPermissionsStore } from '../../core/auth/user-permissions.store';
import { ThemeService } from '../../core/theme/theme.service';
import { BrandLogoComponent } from '../../shared/components/brand-logo.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { API_BASE_URL } from '../../core/api/api.config';

type AuthTab = 'signup' | 'login';

@Component({
  selector: 'app-auth',
  standalone: true,
  imports: [FormsModule, RouterLink, BrandLogoComponent, ButtonComponent, IconComponent, InputComponent],
  templateUrl: './auth.component.html',
})
export class AuthComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly perms = inject(UserPermissionsStore);
  private readonly http = inject(HttpClient);
  protected readonly theme = inject(ThemeService);

  activeTab = signal<AuthTab>((this.route.snapshot.data['tab'] as AuthTab) ?? 'signup');

  readonly features = [
    { label: 'HR, Attendance, Leave & Self Service', dot: 'bg-sky-300' },
    { label: 'Entitlement-checked, module by module', dot: 'bg-violet-300' },
    { label: 'Your own admin portal for the whole org', dot: 'bg-blue-300' },
  ];

  form = { organisationName: '', firstName: '', lastName: '', email: '', password: '' };
  loading = signal(false);
  error = signal('');

  loginForm = { email: '', password: '' };
  loginLoading = signal(false);
  loginError = signal('');

  // Set once the server confirms the password was right but MFA is enabled on the
  // account (§6.6) — the form then shows a code input instead of resubmitting.
  mfaStep = signal(false);
  mfaCode = '';

  ssoNotice = signal('');
  ssoLoading = signal(false);

  selectTab(tab: AuthTab): void {
    this.activeTab.set(tab);
    this.error.set('');
    this.loginError.set('');
    this.ssoNotice.set('');
    this.cancelMfaStep();
  }

  async attemptSso(provider: 'Google' | 'Microsoft'): Promise<void> {
    const domain = this.loginForm.email.trim().split('@')[1];
    if (!domain) {
      this.ssoNotice.set('Enter your work email above to sign in with SSO.');
      return;
    }

    this.ssoLoading.set(true);
    this.ssoNotice.set('');
    try {
      const check = await firstValueFrom(
        this.http.get<{ ssoEnabled: boolean; providers: string[]; orgId?: string }>(
          `${API_BASE_URL}/api/public/auth/sso/check?domain=${encodeURIComponent(domain)}`
        )
      );

      if (!check.ssoEnabled || !check.orgId) {
        this.ssoNotice.set('SSO is not configured for your organisation. Contact your administrator.');
        return;
      }

      const prov = provider.toLowerCase();
      if (!check.providers.includes(prov)) {
        this.ssoNotice.set(`${provider} SSO is not configured for your organisation.`);
        return;
      }

      // Hand off to the backend redirect — this navigates the browser away.
      window.location.href = `${API_BASE_URL}/api/public/auth/sso/redirect?provider=${prov}&orgId=${check.orgId}`;
    } catch {
      this.ssoNotice.set('Could not check SSO configuration. Try again.');
    } finally {
      this.ssoLoading.set(false);
    }
  }

  async submit(): Promise<void> {
    if (!this.form.organisationName.trim()) return;

    this.loading.set(true);
    this.error.set('');

    try {
      await this.auth.signUp({
        organisationName: this.form.organisationName,
        planCode: 'HRMS_ENTERPRISE',
        firstName: this.form.firstName,
        lastName: this.form.lastName,
        email: this.form.email,
        password: this.form.password,
      });
      this.router.navigate(['/desktop']);
    } catch {
      this.error.set('Something went wrong creating your organisation — check the details and try again.');
    } finally {
      this.loading.set(false);
    }
  }

  async submitLogin(): Promise<void> {
    if (!this.loginForm.email.trim() || !this.loginForm.password) return;
    if (this.mfaStep() && !this.mfaCode.trim()) return;

    this.loginLoading.set(true);
    this.loginError.set('');

    try {
      const result = await this.auth.logIn({ ...this.loginForm, code: this.mfaCode || undefined });
      if (result.mfaRequired) {
        this.mfaStep.set(true);
        return;
      }
      this.perms.invalidate();
      await this.perms.ensureLoaded();
      if (this.perms.isKioskOnly()) {
        this.router.navigate(['/kiosk/face-attendance']);
      } else {
        this.router.navigate(['/desktop']);
      }
    } catch {
      this.loginError.set(this.mfaStep() ? 'Invalid authentication code.' : 'Invalid email or password.');
    } finally {
      this.loginLoading.set(false);
    }
  }

  cancelMfaStep(): void {
    this.mfaStep.set(false);
    this.mfaCode = '';
    this.loginError.set('');
  }
}
