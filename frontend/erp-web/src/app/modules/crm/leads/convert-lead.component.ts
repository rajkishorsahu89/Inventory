import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { ToastService } from '../../../core/toast/toast.service';
import { LeadService } from './lead.service';

@Component({
  selector: 'app-convert-lead',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent],
  templateUrl: './convert-lead.component.html',
})
export class ConvertLeadComponent {
  private readonly leadService = inject(LeadService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly breadcrumbs = [{ label: 'Leads', routerLink: '/crm/leads' }, { label: 'Convert Lead' }];

  private readonly leadId = this.route.snapshot.paramMap.get('id')!;

  saving = signal(false);
  error = signal('');

  form = { opportunityTitle: '', estimatedValue: 0, expectedCloseDate: '' };

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.leadService.convert(this.leadId, {
        opportunityTitle: this.form.opportunityTitle,
        estimatedValue: Number(this.form.estimatedValue),
        expectedCloseDate: this.form.expectedCloseDate || null,
      });
      this.toast.success('Lead converted — contact and opportunity created.');
      await this.router.navigate(['/crm/opportunities']);
    } catch {
      this.error.set('Could not convert this lead — it may not be qualified, or has already been converted.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/crm/leads']);
  }
}
