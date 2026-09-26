import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Contact, ContactService } from '../contacts/contact.service';
import { OpportunityService } from './opportunity.service';

@Component({
  selector: 'app-opportunity-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './opportunity-form.component.html',
})
export class OpportunityFormComponent implements OnInit {
  private readonly opportunityService = inject(OpportunityService);
  private readonly contactService = inject(ContactService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Opportunities', routerLink: '/crm/opportunities' }, { label: 'New Opportunity' }];

  contacts = signal<Contact[]>([]);
  loading = signal(true);
  saving = signal(false);
  error = signal('');

  form = { contactId: '', title: '', estimatedValue: 0, expectedCloseDate: '' };

  contactOptions = computed<SelectOption[]>(() =>
    this.contacts().map((c) => ({ value: c.id, label: `${c.firstName} ${c.lastName} — ${c.companyName}` }))
  );

  async ngOnInit(): Promise<void> {
    this.contacts.set(await this.contactService.getAll());
    this.form.contactId = this.contactOptions()[0]?.value ?? '';
    this.loading.set(false);
  }

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.opportunityService.create({
        contactId: this.form.contactId,
        title: this.form.title,
        estimatedValue: Number(this.form.estimatedValue),
        expectedCloseDate: this.form.expectedCloseDate || null,
      });
      this.toast.success(`${this.form.title} added.`);
      await this.router.navigate(['/crm/opportunities']);
    } catch {
      this.error.set('Could not create this opportunity — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/crm/opportunities']);
  }
}
