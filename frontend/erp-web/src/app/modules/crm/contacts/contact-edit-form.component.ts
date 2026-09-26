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
import { ContactService } from './contact.service';

@Component({
  selector: 'app-contact-edit-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './contact-edit-form.component.html',
})
export class ContactEditFormComponent implements OnInit {
  private readonly contactService = inject(ContactService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly contactId = this.route.snapshot.paramMap.get('id')!;

  readonly breadcrumbs = [{ label: 'Contacts', routerLink: '/crm/contacts' }, { label: 'Edit Contact' }];

  loading = signal(true);
  saving = signal(false);
  error = signal('');

  form = { firstName: '', lastName: '', email: '', phone: '', companyName: '' };

  async ngOnInit(): Promise<void> {
    const contacts = await this.contactService.getAll();
    const contact = contacts.find((c) => c.id === this.contactId);
    if (contact) {
      this.form = {
        firstName: contact.firstName,
        lastName: contact.lastName,
        email: contact.email,
        phone: contact.phone ?? '',
        companyName: contact.companyName,
      };
    }
    this.loading.set(false);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.contactService.update(this.contactId, {
        firstName: this.form.firstName,
        lastName: this.form.lastName,
        email: this.form.email,
        phone: this.form.phone || null,
        companyName: this.form.companyName,
      });
      this.toast.success('Contact updated.');
      await this.router.navigate(['/crm/contacts']);
    } catch {
      this.error.set('Could not save these changes — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/crm/contacts']);
  }
}
