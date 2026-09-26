import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { LeadService, LeadSource } from './lead.service';

const SOURCE_OPTIONS: SelectOption[] = [
  { value: 'Website', label: 'Website' },
  { value: 'Referral', label: 'Referral' },
  { value: 'ColdCall', label: 'Cold call' },
  { value: 'Other', label: 'Other' },
];

@Component({
  selector: 'app-lead-edit-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent],
  templateUrl: './lead-edit-form.component.html',
})
export class LeadEditFormComponent implements OnInit {
  private readonly leadService = inject(LeadService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly leadId = this.route.snapshot.paramMap.get('id')!;

  readonly breadcrumbs = [{ label: 'Leads', routerLink: '/crm/leads' }, { label: 'Edit Lead' }];
  readonly sourceOptions = SOURCE_OPTIONS;

  loading = signal(true);
  saving = signal(false);
  error = signal('');

  form = { firstName: '', lastName: '', company: '', email: '', phone: '', source: 'Website' };

  async ngOnInit(): Promise<void> {
    const leads = await this.leadService.getAll();
    const lead = leads.find((l) => l.id === this.leadId);
    if (lead) {
      this.form = {
        firstName: lead.firstName,
        lastName: lead.lastName,
        company: lead.company,
        email: lead.email,
        phone: lead.phone ?? '',
        source: lead.source,
      };
    }
    this.loading.set(false);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.leadService.update(this.leadId, {
        firstName: this.form.firstName,
        lastName: this.form.lastName,
        company: this.form.company,
        email: this.form.email,
        phone: this.form.phone || null,
        source: this.form.source as LeadSource,
      });
      this.toast.success('Lead updated.');
      await this.router.navigate(['/crm/leads']);
    } catch {
      this.error.set('Could not save these changes — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/crm/leads']);
  }
}
