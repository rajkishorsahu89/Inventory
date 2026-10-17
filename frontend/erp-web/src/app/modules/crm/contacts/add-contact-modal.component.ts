import { Component, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { ToastService } from '../../../core/toast/toast.service';
import { ContactService } from './contact.service';

@Component({
  selector: 'app-add-contact-modal',
  standalone: true,
  imports: [FormsModule, ButtonComponent, InputComponent, ModalComponent],
  template: `
    <app-modal title="Add contact" subtitle="Create a new contact" icon="user-circle" (close)="cancel()">
      <form (ngSubmit)="save()" class="p-6">
        <div class="grid grid-cols-2 gap-x-6 gap-y-4">
          <app-input label="First name" [required]="true" [(ngModel)]="form.firstName" name="firstName" />
          <app-input label="Last name" [required]="true" [(ngModel)]="form.lastName" name="lastName" />
          <div class="col-span-full">
            <app-input label="Company" [required]="true" [(ngModel)]="form.companyName" name="companyName" />
          </div>
          <app-input label="Email" type="email" [required]="true" [(ngModel)]="form.email" name="email" />
          <app-input label="Phone" [(ngModel)]="form.phone" name="phone" />
        </div>

        @if (error()) {
          <p class="mt-4 text-[13px] text-danger">{{ error() }}</p>
        }

        <div class="mt-6 flex justify-end gap-3 border-t border-border pt-5">
          <app-button type="button" variant="secondary" (click)="cancel()">Cancel</app-button>
          <app-button type="submit" [loading]="saving()" [disabled]="!isValid()">Add contact</app-button>
        </div>
      </form>
    </app-modal>
  `,
})
export class AddContactModalComponent {
  private readonly contactService = inject(ContactService);
  private readonly toast = inject(ToastService);

  saved = output<void>();
  closed = output<void>();

  saving = signal(false);
  error = signal('');

  form = { firstName: '', lastName: '', email: '', phone: '', companyName: '' };

  isValid(): boolean {
    return !!(this.form.firstName.trim() && this.form.lastName.trim() && this.form.companyName.trim() && this.form.email.trim());
  }

  async save(): Promise<void> {
    if (!this.isValid()) return;
    this.saving.set(true);
    this.error.set('');
    try {
      await this.contactService.create({
        firstName: this.form.firstName.trim(),
        lastName: this.form.lastName.trim(),
        email: this.form.email.trim(),
        phone: this.form.phone.trim() || null,
        companyName: this.form.companyName.trim(),
      });
      this.toast.success(`${this.form.firstName} ${this.form.lastName} added.`);
      this.saved.emit();
    } catch {
      this.error.set('Could not create this contact — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.closed.emit();
  }
}
