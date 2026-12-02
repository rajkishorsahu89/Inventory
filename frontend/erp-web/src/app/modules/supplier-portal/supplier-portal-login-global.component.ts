import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { BrandLogoComponent } from '../../shared/components/brand-logo.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { OrgChoice, SupplierAuthService } from './supplier-auth.service';

@Component({
  selector: 'app-supplier-portal-login-global',
  standalone: true,
  imports: [FormsModule, BrandLogoComponent, ButtonComponent, CardComponent, IconComponent, InputComponent],
  templateUrl: './supplier-portal-login-global.component.html',
})
export class SupplierPortalLoginGlobalComponent {
  private readonly supplierAuth = inject(SupplierAuthService);
  private readonly router = inject(Router);

  readonly FEATURES = [
    { icon: 'file-text', tag: 'PO', label: 'Purchase Orders', desc: 'Acknowledge · Track' },
    { icon: 'banknote', tag: 'Invoice', label: 'Invoice Submission', desc: 'Submit · Track payment' },
    { icon: 'truck', tag: 'Delivery', label: 'Delivery Notify', desc: 'Log shipments · GRN' },
    { icon: 'chat-bubble-left-right', tag: 'RFQ', label: 'RFQ Responses', desc: 'Quote · Line pricing' },
  ];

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
