import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { LeadService, LeadSource } from './lead.service';

const SOURCE_OPTIONS: SelectOption[] = [
  { value: 'Website', label: 'Website' },
  { value: 'Referral', label: 'Referral' },
  { value: 'ColdCall', label: 'Cold call' },
  { value: 'Other', label: 'Other' },
];

@Component({
  selector: 'app-lead-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './lead-form.component.html',
})
export class LeadFormComponent {
  private readonly leadService = inject(LeadService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Leads', routerLink: '/crm/leads' }, { label: 'New Lead' }];
  readonly sourceOptions = SOURCE_OPTIONS;

  saving = signal(false);
  error = signal('');

  form = { firstName: '', lastName: '', company: '', email: '', phone: '', source: 'Website' };

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.leadService.create({
        firstName: this.form.firstName,
        lastName: this.form.lastName,
        company: this.form.company,
        email: this.form.email,
        phone: this.form.phone || null,
        source: this.form.source as LeadSource,
      });
      this.toast.success(`${this.form.firstName} ${this.form.lastName} added as a lead.`);
      await this.router.navigate(['/crm/leads']);
    } catch {
      this.error.set('Could not create this lead — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/crm/leads']);
  }
}
