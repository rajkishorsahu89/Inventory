import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { ThemeService } from '../../core/theme/theme.service';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';

type AuthTab = 'signup' | 'login';

@Component({
  selector: 'app-auth',
  standalone: true,
  imports: [FormsModule, ButtonComponent, InputComponent],
  templateUrl: './auth.component.html',
})
export class AuthComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly theme = inject(ThemeService);

  activeTab = signal<AuthTab>((this.route.snapshot.data['tab'] as AuthTab) ?? 'signup');

  readonly features = [
    'HR, Attendance, Leave & Self Service',
    'Entitlement-checked, module by module',
    'Your own admin portal for the whole org',
  ];

  organisationName = '';
  loading = signal(false);
  error = signal('');

  loginEmail = '';
  loginPassword = '';
  loginNotice = signal('');

  selectTab(tab: AuthTab): void {
    this.activeTab.set(tab);
    this.error.set('');
    this.loginNotice.set('');
  }

  // No email/password backend exists yet — real sign-in arrives with Entra
  // External ID (§6.6). Surfacing this on interaction rather than pretending to
  // authenticate, or silently doing nothing.
  attemptPasswordLogin(): void {
    this.loginNotice.set("Email/password sign-in isn't connected yet — try SSO below, or start a free trial.");
  }

  attemptSso(provider: 'Google' | 'Microsoft'): void {
    this.loginNotice.set(`${provider} SSO arrives with Entra External ID (§6.6) — not connected in this build yet.`);
  }

  async submit(): Promise<void> {
    if (!this.organisationName.trim()) return;

    this.loading.set(true);
    this.error.set('');

    try {
      await this.auth.signUp({ organisationName: this.organisationName, planCode: 'HRMS_ENTERPRISE' });
      this.router.navigate(['/dashboard']);
    } catch {
      this.error.set('Something went wrong creating your organisation. Please try again.');
    } finally {
      this.loading.set(false);
    }
  }
}
