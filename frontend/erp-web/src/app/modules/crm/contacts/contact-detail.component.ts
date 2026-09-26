import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Contact, ContactActivity, ContactService } from './contact.service';

const ACTIVITY_TYPE_OPTIONS: SelectOption[] = [
  { value: 'Call', label: 'Call' },
  { value: 'Email', label: 'Email' },
  { value: 'Meeting', label: 'Meeting' },
  { value: 'Note', label: 'Note' },
];

function toLocalDateTimeInputValue(date: Date): string {
  const pad = (n: number) => n.toString().padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

@Component({
  selector: 'app-contact-detail',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, PageHeaderComponent, SelectComponent, SkeletonComponent,
  ],
  templateUrl: './contact-detail.component.html',
})
export class ContactDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly contactService = inject(ContactService);
  private readonly toast = inject(ToastService);

  readonly activityTypeOptions = ACTIVITY_TYPE_OPTIONS;
  readonly id = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  contact = signal<Contact | null>(null);
  activities = signal<ContactActivity[]>([]);

  form = { type: 'Call', subject: '', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
  logging = signal(false);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  isEmailType(): boolean {
    return this.form.type === 'Email';
  }

  canSubmit(): boolean {
    return this.form.notes.trim().length > 0 && (!this.isEmailType() || this.form.subject.trim().length > 0);
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [contact, activities] = await Promise.all([
        this.contactService.getById(this.id),
        this.contactService.getActivities(this.id),
      ]);
      this.contact.set(contact);
      this.activities.set(activities);
    } finally {
      this.loading.set(false);
    }
  }

  async logActivity(): Promise<void> {
    if (!this.canSubmit()) return;

    this.logging.set(true);
    try {
      if (this.isEmailType()) {
        await this.contactService.sendEmail(this.id, { subject: this.form.subject.trim(), body: this.form.notes.trim() });
        this.toast.success('Email sent.');
      } else {
        await this.contactService.logActivity(this.id, {
          type: this.form.type,
          notes: this.form.notes.trim(),
          occurredAt: new Date(this.form.occurredAt).toISOString(),
        });
        this.toast.success('Activity logged.');
      }
      this.form = { type: 'Call', subject: '', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
      await this.refresh();
    } catch {
      this.toast.error(this.isEmailType() ? 'Could not send this email.' : 'Could not log this activity.');
    } finally {
      this.logging.set(false);
    }
  }
}
