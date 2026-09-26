import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { OpportunityService } from './opportunity.service';

@Component({
  selector: 'app-opportunity-edit-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './opportunity-edit-form.component.html',
})
export class OpportunityEditFormComponent implements OnInit {
  private readonly opportunityService = inject(OpportunityService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly opportunityId = this.route.snapshot.paramMap.get('id')!;

  readonly breadcrumbs = [{ label: 'Opportunities', routerLink: '/crm/opportunities' }, { label: 'Edit Opportunity' }];

  loading = signal(true);
  saving = signal(false);
  error = signal('');

  form = { title: '', estimatedValue: 0, expectedCloseDate: '' };

  async ngOnInit(): Promise<void> {
    const opportunities = await this.opportunityService.getAll();
    const opportunity = opportunities.find((o) => o.id === this.opportunityId);
    if (opportunity) {
      this.form = {
        title: opportunity.title,
        estimatedValue: opportunity.estimatedValue,
        expectedCloseDate: opportunity.expectedCloseDate ?? '',
      };
    }
    this.loading.set(false);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.opportunityService.update(this.opportunityId, {
        title: this.form.title,
        estimatedValue: Number(this.form.estimatedValue),
        expectedCloseDate: this.form.expectedCloseDate || null,
      });
      this.toast.success('Opportunity updated.');
      await this.router.navigate(['/crm/opportunities']);
    } catch {
      this.error.set('Could not save these changes — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/crm/opportunities']);
  }
}
