import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { SupplierAuthService } from './supplier-auth.service';

@Component({
  selector: 'app-supplier-portal-login',
  standalone: true,
  imports: [FormsModule, RouterLink, ButtonComponent, CardComponent, IconComponent, InputComponent],
  templateUrl: './supplier-portal-login.component.html',
})
export class SupplierPortalLoginComponent {
  private readonly supplierAuth = inject(SupplierAuthService);
  private readonly route = inject(ActivatedRoute);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;

  email = '';
  sending = signal(false);
  sent = signal(false);
  error = signal('');

  async send(): Promise<void> {
    if (!this.email.trim()) return;
    this.sending.set(true);
    this.error.set('');
    try {
      await this.supplierAuth.requestLoginLink(this.organisationId, this.email.trim());
      this.sent.set(true);
    } catch {
      this.error.set('Something went wrong. Please try again.');
    } finally {
      this.sending.set(false);
    }
  }
}
