import { Component, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Lead, LeadService, LeadSource } from './lead.service';

const SOURCE_OPTIONS: SelectOption[] = [
  { value: 'Website', label: 'Website' },
  { value: 'Referral', label: 'Referral' },
  { value: 'ColdCall', label: 'Cold call' },
  { value: 'Other', label: 'Other' },
];

@Component({
  selector: 'app-add-lead-modal',
  standalone: true,
  imports: [FormsModule, ButtonComponent, IconComponent, InputComponent, ModalComponent, SelectComponent],
  template: `
    <app-modal title="Add lead" subtitle="Create a new lead in the pipeline" icon="target" (close)="cancel()">
      <form (ngSubmit)="save()" class="p-6">
        <div class="grid grid-cols-2 gap-x-6 gap-y-4">
          <app-input label="First name" [required]="true" [(ngModel)]="form.firstName" name="firstName" />
          <app-input label="Last name" [required]="true" [(ngModel)]="form.lastName" name="lastName" />
          <div class="col-span-full">
            <app-input label="Company" [required]="true" [(ngModel)]="form.company" name="company" />
          </div>
          <app-input label="Email" type="email" [required]="true" [(ngModel)]="form.email" name="email" (ngModelChange)="onEmailChange($event)" />
          <app-input label="Phone" [(ngModel)]="form.phone" name="phone" />
          <div class="col-span-full">
            <app-select label="Source" [required]="true" [options]="sourceOptions" [(ngModel)]="form.source" name="source" />
          </div>
          <div class="col-span-full">
            <app-input label="Campaign / UTM source" placeholder="e.g. Google Ads Q4, Trade Show Mumbai" [(ngModel)]="form.campaignName" name="campaignName" />
          </div>
        </div>

        @if (duplicates().length > 0) {
          <div class="mt-4 rounded-lg border border-warning/40 bg-warning/5 p-3">
            <div class="flex items-start gap-2">
              <app-icon name="alert-triangle" [size]="4" class="mt-0.5 shrink-0 text-warning" />
              <div>
                <p class="text-[12px] font-medium text-fg">Possible duplicate{{ duplicates().length > 1 ? 's' : '' }} found</p>
                <ul class="mt-1 space-y-0.5">
                  @for (d of duplicates(); track d.id) {
                    <li class="text-[12px] text-fg-muted">{{ d.firstName }} {{ d.lastName }} · {{ d.email }} · {{ d.status }}</li>
                  }
                </ul>
              </div>
            </div>
          </div>
        }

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
  duplicates = signal<Lead[]>([]);
  private dupCheckTimer: ReturnType<typeof setTimeout> | null = null;

  form = { firstName: '', lastName: '', company: '', email: '', phone: '', source: 'Website', campaignName: '' };

  isValid(): boolean {
    return !!(this.form.firstName.trim() && this.form.lastName.trim() && this.form.company.trim() && this.form.email.trim());
  }

  onEmailChange(email: string): void {
    if (this.dupCheckTimer) clearTimeout(this.dupCheckTimer);
    this.dupCheckTimer = setTimeout(async () => {
      if (!email.includes('@')) { this.duplicates.set([]); return; }
      try {
        this.duplicates.set(await this.leadService.checkDuplicate(email));
      } catch { this.duplicates.set([]); }
    }, 400);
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
        campaignName: this.form.campaignName || null,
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
