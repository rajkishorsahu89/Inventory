import { Component, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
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
  selector: 'app-add-lead-modal',
  standalone: true,
  imports: [FormsModule, ButtonComponent, InputComponent, ModalComponent, SelectComponent],
  template: `
    <app-modal title="Add lead" subtitle="Create a new lead in the pipeline" icon="target" (close)="cancel()">
      <form (ngSubmit)="save()" class="p-6">
        <div class="grid grid-cols-2 gap-x-6 gap-y-4">
          <app-input label="First name" [required]="true" [(ngModel)]="form.firstName" name="firstName" />
          <app-input label="Last name" [required]="true" [(ngModel)]="form.lastName" name="lastName" />
          <div class="col-span-full">
            <app-input label="Company" [required]="true" [(ngModel)]="form.company" name="company" />
          </div>
          <app-input label="Email" type="email" [required]="true" [(ngModel)]="form.email" name="email" />
          <app-input label="Phone" [(ngModel)]="form.phone" name="phone" />
          <div class="col-span-full">
            <app-select label="Source" [required]="true" [options]="sourceOptions" [(ngModel)]="form.source" name="source" />
          </div>
        </div>

        @if (error()) {
          <p class="mt-4 text-[13px] text-danger">{{ error() }}</p>
        }

        <div class="mt-6 flex justify-end gap-3 border-t border-border pt-5">
          <app-button type="button" variant="secondary" (click)="cancel()">Cancel</app-button>
          <app-button type="submit" [loading]="saving()" [disabled]="!isValid()">Add lead</app-button>
        </div>
      </form>
    </app-modal>
  `,
})
export class AddLeadModalComponent {
  private readonly leadService = inject(LeadService);
  private readonly toast = inject(ToastService);

  saved = output<void>();
  closed = output<void>();

  readonly sourceOptions = SOURCE_OPTIONS;
  saving = signal(false);
  error = signal('');

  form = { firstName: '', lastName: '', company: '', email: '', phone: '', source: 'Website' };

  isValid(): boolean {
    return !!(this.form.firstName.trim() && this.form.lastName.trim() && this.form.company.trim() && this.form.email.trim());
  }

  async save(): Promise<void> {
    if (!this.isValid()) return;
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
      this.saved.emit();
    } catch {
      this.error.set('Could not create this lead — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.closed.emit();
  }
}
