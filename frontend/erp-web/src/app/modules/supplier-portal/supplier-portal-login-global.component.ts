import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { OrgChoice, SupplierAuthService } from './supplier-auth.service';

@Component({
  selector: 'app-supplier-portal-login-global',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent],
  templateUrl: './supplier-portal-login-global.component.html',
})
export class SupplierPortalLoginGlobalComponent {
  private readonly supplierAuth = inject(SupplierAuthService);
  private readonly router = inject(Router);

  email = '';
  sending = signal(false);
  sent = signal(false);
  error = signal('');

  // Multi-org picker state
  multipleOrgs = signal(false);
  orgChoices = signal<OrgChoice[]>([]);
  orgSending = signal<string | null>(null); // orgId being sent

  async send(): Promise<void> {
    if (!this.email.trim()) return;
    this.sending.set(true);
    this.error.set('');
    this.multipleOrgs.set(false);
    try {
      const result = await this.supplierAuth.requestLoginLinkGlobal(this.email.trim());
      if (result.multipleOrgs && result.orgs) {
        this.orgChoices.set(result.orgs);
        this.multipleOrgs.set(true);
      } else {
        this.sent.set(true);
      }
    } catch {
      this.error.set('Something went wrong. Please try again.');
    } finally {
      this.sending.set(false);
    }
  }

  async sendForOrg(org: OrgChoice): Promise<void> {
    this.orgSending.set(org.id);
    this.error.set('');
    try {
      await this.supplierAuth.requestLoginLink(org.id, this.email.trim());
      this.multipleOrgs.set(false);
      this.sent.set(true);
    } catch {
      this.error.set('Something went wrong. Please try again.');
    } finally {
      this.orgSending.set(null);
    }
  }

  reset(): void {
    this.sent.set(false);
    this.multipleOrgs.set(false);
    this.orgChoices.set([]);
  }
}
