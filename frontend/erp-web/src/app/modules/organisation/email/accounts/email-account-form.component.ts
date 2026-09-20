import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../../shared/components/button.component';
import { CardComponent } from '../../../../shared/components/card.component';
import { InputComponent } from '../../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../../shared/components/select.component';
import { ToastService } from '../../../../core/toast/toast.service';
import { EmailService } from '../email.service';

// Decorative today — see EmailAccount's own comment on why Service/Domain/
// Enable Incoming aren't wired to a real transport yet.
const SERVICE_OPTIONS: SelectOption[] = [
  { value: '', label: 'Custom' },
  { value: 'GMail', label: 'GMail' },
  { value: 'Outlook', label: 'Outlook' },
  { value: 'Yahoo Mail', label: 'Yahoo Mail' },
  { value: 'SendGrid', label: 'SendGrid' },
];

@Component({
  selector: 'app-email-account-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './email-account-form.component.html',
})
export class EmailAccountFormComponent {
  private readonly emailService = inject(EmailService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  readonly serviceOptions = SERVICE_OPTIONS;
  saving = signal(false);

  form = { name: '', fromDisplayName: '', service: '', domain: '', enableIncoming: false, enableOutgoing: true };

  get isValid(): boolean {
    return !!this.form.name.trim() && !!this.form.fromDisplayName.trim();
  }

  async save(): Promise<void> {
    if (!this.isValid) return;

    this.saving.set(true);
    try {
      await this.emailService.createAccount({
        name: this.form.name.trim(),
        fromDisplayName: this.form.fromDisplayName.trim(),
        service: this.form.service || null,
        domain: this.form.domain.trim() || null,
        enableIncoming: this.form.enableIncoming,
        enableOutgoing: this.form.enableOutgoing,
      });
      this.toast.success('Email account added.');
      this.router.navigate(['/organisation/email/accounts']);
    } catch {
      this.toast.error('Could not add this email account.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/organisation/email/accounts']);
  }
}
