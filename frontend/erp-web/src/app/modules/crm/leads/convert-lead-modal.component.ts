import { Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { ToastService } from '../../../core/toast/toast.service';
import { LeadService } from './lead.service';

@Component({
  selector: 'app-convert-lead-modal',
  standalone: true,
  imports: [FormsModule, ButtonComponent, InputComponent, ModalComponent],
  template: `
    <app-modal title="Convert to Opportunity" subtitle="Creates a contact and a new opportunity" icon="arrow-right" (close)="closed.emit()">
      <form (ngSubmit)="save()" class="p-6">
        <p class="mb-5 text-[13px] text-fg-muted">
          This creates a Contact from the lead's details and a linked Opportunity.
        </p>
        <div class="grid grid-cols-2 gap-x-6 gap-y-4">
          <div class="col-span-full">
            <app-input
              label="Opportunity title"
              [required]="true"
              [(ngModel)]="form.opportunityTitle"
              name="opportunityTitle"
              placeholder="e.g. Acme Corp — Annual License"
            />
          </div>
          <app-input label="Estimated value" type="number" [required]="true" [(ngModel)]="form.estimatedValue" name="estimatedValue" />
          <app-input label="Expected close date" type="date" [(ngModel)]="form.expectedCloseDate" name="expectedCloseDate" />
        </div>

        @if (error()) {
          <p class="mt-4 text-[13px] text-danger">{{ error() }}</p>
        }

        <div class="mt-6 flex justify-end gap-3 border-t border-border pt-5">
          <app-button type="button" variant="secondary" (click)="closed.emit()">Cancel</app-button>
          <app-button type="submit" [loading]="saving()" [disabled]="!form.opportunityTitle.trim()">Convert →</app-button>
        </div>
      </form>
    </app-modal>
  `,
})
export class ConvertLeadModalComponent {
  private readonly leadService = inject(LeadService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  leadId = input.required<string>();
  leadName = input('');

  closed = output<void>();

  saving = signal(false);
  error = signal('');

  form = { opportunityTitle: '', estimatedValue: 0, expectedCloseDate: '' };

  async save(): Promise<void> {
    if (!this.form.opportunityTitle.trim()) return;
    this.saving.set(true);
    this.error.set('');
    try {
      await this.leadService.convert(this.leadId(), {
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
}
