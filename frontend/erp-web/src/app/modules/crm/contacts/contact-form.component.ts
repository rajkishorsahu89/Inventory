import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { ToastService } from '../../../core/toast/toast.service';
import { ContactService } from './contact.service';

@Component({
  selector: 'app-contact-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent],
  templateUrl: './contact-form.component.html',
})
export class ContactFormComponent {
  private readonly contactService = inject(ContactService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Contacts', routerLink: '/crm/contacts' }, { label: 'New Contact' }];

  saving = signal(false);
  error = signal('');

  form = { firstName: '', lastName: '', email: '', phone: '', companyName: '' };

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.contactService.create({
        firstName: this.form.firstName,
        lastName: this.form.lastName,
        email: this.form.email,
        phone: this.form.phone || null,
        companyName: this.form.companyName,
      });
      this.toast.success(`${this.form.firstName} ${this.form.lastName} added.`);
      await this.router.navigate(['/crm/contacts']);
    } catch {
      this.error.set('Could not create this contact — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/crm/contacts']);
  }
}
