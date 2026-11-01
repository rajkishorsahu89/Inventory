import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Opportunity, OpportunityService } from './opportunity.service';

@Component({
  selector: 'app-edit-opportunity-modal',
  standalone: true,
  imports: [FormsModule, ButtonComponent, InputComponent, ModalComponent],
  template: `
    <app-modal title="Edit opportunity" subtitle="Update deal details" icon="pencil" (close)="cancel()">
      <form (ngSubmit)="save()" class="p-6">
        <div class="space-y-4">
          <app-input label="Title" [required]="true" [(ngModel)]="form.title" name="title" />

          <div class="grid grid-cols-2 gap-4">
            <div>
              <label class="mb-1 block text-[11px] font-medium text-fg">
                Estimated value <span class="text-danger">*</span>
              </label>
              <input
                type="number"
                [(ngModel)]="form.estimatedValue"
                name="estimatedValue"
                min="0"
                step="1000"
                class="w-full rounded-lg border border-border bg-surface-hover px-3 py-2 text-[13px] text-fg focus:border-primary focus:bg-surface focus:outline-none focus:ring-2 focus:ring-primary/20"
              />
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-medium text-fg">Expected close date</label>
              <input
                type="date"
                [(ngModel)]="form.expectedCloseDate"
                name="expectedCloseDate"
                [min]="today"
                class="w-full rounded-lg border border-border bg-surface-hover px-3 py-2 text-[13px] text-fg focus:border-primary focus:bg-surface focus:outline-none focus:ring-2 focus:ring-primary/20"
              />
              @if (form.expectedCloseDate && form.expectedCloseDate < today) {
                <p class="mt-1 text-[11px] text-warning">Close date is in the past.</p>
              }
            </div>
          </div>
        </div>

        @if (error()) {
          <p class="mt-4 text-[13px] text-danger">{{ error() }}</p>
        }

        <div class="mt-6 flex justify-end gap-3 border-t border-border pt-5">
          <app-button type="button" variant="secondary" (click)="cancel()">Cancel</app-button>
          <app-button type="submit" [loading]="saving()" [disabled]="!isValid()">Save changes</app-button>
        </div>
      </form>
    </app-modal>
  `,
})
export class EditOpportunityModalComponent implements OnInit {
  private readonly opportunityService = inject(OpportunityService);
  private readonly toast = inject(ToastService);

  opportunity = input.required<Opportunity>();
  saved = output<void>();
  closed = output<void>();

  saving = signal(false);
  error = signal('');
  readonly today = new Date().toISOString().slice(0, 10);

  form = { title: '', estimatedValue: 0, expectedCloseDate: '' };

  ngOnInit(): void {
    const o = this.opportunity();
    this.form = {
      title: o.title,
      estimatedValue: o.estimatedValue,
      expectedCloseDate: o.expectedCloseDate ? o.expectedCloseDate.slice(0, 10) : '',
    };
  }

  isValid(): boolean {
    return !!(this.form.title.trim() && this.form.estimatedValue >= 0);
  }

  async save(): Promise<void> {
    if (!this.isValid()) return;
    this.saving.set(true);
    this.error.set('');
    try {
      await this.opportunityService.update(this.opportunity().id, {
        title: this.form.title.trim(),
        estimatedValue: Number(this.form.estimatedValue),
        expectedCloseDate: this.form.expectedCloseDate || null,
      });
      this.toast.success(`"${this.form.title}" updated.`);
      this.saved.emit();
    } catch {
      this.error.set('Could not update this opportunity — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.closed.emit();
  }
}
