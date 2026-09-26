import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { OrgUser, UsersService } from '../../team/users.service';
import { Contact, ContactService } from '../contacts/contact.service';
import { Activity, Opportunity, OpportunityService } from './opportunity.service';

const STAGE_TONES: Record<string, BadgeTone> = {
  Qualification: 'neutral',
  Proposal: 'primary',
  Negotiation: 'warning',
  Won: 'success',
  Lost: 'danger',
};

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
  selector: 'app-opportunity-detail',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, PageHeaderComponent, SelectComponent, SkeletonComponent,
  ],
  templateUrl: './opportunity-detail.component.html',
})
export class OpportunityDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly opportunityService = inject(OpportunityService);
  private readonly contactService = inject(ContactService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);

  readonly activityTypeOptions = ACTIVITY_TYPE_OPTIONS;
  readonly id = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  opportunity = signal<Opportunity | null>(null);
  contacts = signal<Contact[]>([]);
  activities = signal<Activity[]>([]);
  users = signal<OrgUser[]>([]);
  reassigning = signal(false);

  readonly ownerOptions = signal<SelectOption[]>([{ value: '', label: 'Unassigned' }]);

  form = { type: 'Call', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
  logging = signal(false);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [opportunity, contacts, activities, users] = await Promise.all([
        this.opportunityService.getById(this.id),
        this.contactService.getAll(),
        this.opportunityService.getActivities(this.id),
        this.usersService.getAll().catch(() => [] as OrgUser[]),
      ]);
      this.opportunity.set(opportunity);
      this.contacts.set(contacts);
      this.activities.set(activities);
      this.users.set(users);
      this.ownerOptions.set([
        { value: '', label: 'Unassigned' },
        ...users.map((u) => ({ value: u.id, label: `${u.firstName} ${u.lastName}` })),
      ]);
    } finally {
      this.loading.set(false);
    }
  }

  contactName(contactId: string): string {
    const contact = this.contacts().find((c) => c.id === contactId);
    return contact ? `${contact.firstName} ${contact.lastName}` : 'Unknown contact';
  }

  stageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
  }

  async reassign(newOwnerId: string): Promise<void> {
    const opportunity = this.opportunity();
    if (!opportunity) return;

    this.reassigning.set(true);
    try {
      await this.opportunityService.reassign(opportunity.id, newOwnerId || null);
      this.opportunity.set({ ...opportunity, ownerId: newOwnerId || null });
      this.toast.success('Owner updated.');
    } catch {
      this.toast.error('Could not reassign this opportunity.');
    } finally {
      this.reassigning.set(false);
    }
  }

  async logActivity(): Promise<void> {
    if (!this.form.notes.trim()) return;

    this.logging.set(true);
    try {
      await this.opportunityService.logActivity(this.id, {
        type: this.form.type,
        notes: this.form.notes.trim(),
        occurredAt: new Date(this.form.occurredAt).toISOString(),
      });
      this.form = { type: 'Call', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
      await this.refresh();
      this.toast.success('Activity logged.');
    } catch {
      this.toast.error('Could not log this activity.');
    } finally {
      this.logging.set(false);
    }
  }
}
