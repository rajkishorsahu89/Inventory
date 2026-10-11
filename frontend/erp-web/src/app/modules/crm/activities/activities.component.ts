import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Contact, ContactService } from '../contacts/contact.service';
import { Lead, LeadService } from '../leads/lead.service';
import { Opportunity, OpportunityService } from '../opportunities/opportunity.service';
import { CrmActivity, CrmActivityService } from './crm-activity.service';

function toLocalDateTimeInputValue(date: Date): string {
  const pad = (n: number) => n.toString().padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

const ACTIVITY_TYPE_OPTIONS: SelectOption[] = [
  { value: 'Call', label: 'Call' },
  { value: 'Email', label: 'Email' },
  { value: 'Meeting', label: 'Meeting' },
  { value: 'Note', label: 'Note' },
];

const ENTITY_TYPE_OPTIONS: SelectOption[] = [
  { value: 'lead', label: 'Lead' },
  { value: 'opportunity', label: 'Opportunity' },
  { value: 'contact', label: 'Contact' },
];

@Component({
  selector: 'app-activities',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    ModalComponent, PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './activities.component.html',
})
export class ActivitiesComponent implements OnInit {
  private readonly leadService = inject(LeadService);
  private readonly opportunityService = inject(OpportunityService);
  private readonly contactService = inject(ContactService);
  private readonly crmActivityService = inject(CrmActivityService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  logging = signal(false);
  showLogModal = signal(false);

  leads = signal<Lead[]>([]);
  opportunities = signal<Opportunity[]>([]);
  contacts = signal<Contact[]>([]);
  activities = signal<CrmActivity[]>([]);

  typeFilter = signal('All');

  readonly TYPES = ['All', 'Call', 'Email', 'Meeting', 'Note'];

  readonly activityTypeOptions = ACTIVITY_TYPE_OPTIONS;
  readonly entityTypeOptions = ENTITY_TYPE_OPTIONS;

  readonly filteredActivities = computed(() => {
    const type = this.typeFilter();
    if (type === 'All') return this.activities();
    return this.activities().filter((a) => a.type === type);
  });

  readonly thisWeekCount = computed(() => {
    const start = new Date();
    start.setDate(start.getDate() - start.getDay());
    start.setHours(0, 0, 0, 0);
    return this.activities().filter((a) => new Date(a.occurredAt) >= start).length;
  });

  readonly todayCount = computed(() => {
    const start = new Date();
    start.setHours(0, 0, 0, 0);
    return this.activities().filter((a) => new Date(a.occurredAt) >= start).length;
  });

  readonly callCount = computed(() => this.activities().filter((a) => a.type === 'Call').length);
  readonly emailCount = computed(() => this.activities().filter((a) => a.type === 'Email').length);
  readonly meetingCount = computed(() => this.activities().filter((a) => a.type === 'Meeting').length);
  readonly noteCount = computed(() => this.activities().filter((a) => a.type === 'Note').length);

  countForType(type: string): number {
    if (type === 'All') return this.activities().length;
    return this.activities().filter((a) => a.type === type).length;
  }

  readonly leadOptions = computed(() =>
    this.leads().map((l) => ({ value: l.id, label: `${l.firstName} ${l.lastName} — ${l.company}` })),
  );
  readonly opportunityOptions = computed(() =>
    this.opportunities().map((o) => ({ value: o.id, label: o.title })),
  );
  readonly contactOptions = computed(() =>
    this.contacts().map((c) => ({ value: c.id, label: `${c.firstName} ${c.lastName} — ${c.companyName}` })),
  );

  logForm = {
    entityType: 'lead' as 'lead' | 'opportunity' | 'contact',
    entityId: '',
    type: 'Call',
    notes: '',
    occurredAt: toLocalDateTimeInputValue(new Date()),
  };
  logError = signal('');

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [leads, opps, contacts] = await Promise.all([
        this.leadService.getAll(),
        this.opportunityService.getAll(),
        this.contactService.getAll(),
      ]);
      this.leads.set(leads);
      this.opportunities.set(opps);
      this.contacts.set(contacts);
      const acts = await this.crmActivityService.getAll(leads, opps, contacts);
      this.activities.set(acts);
    } finally {
      this.loading.set(false);
    }
  }

  openLogModal(): void {
    this.logForm = { entityType: 'lead', entityId: '', type: 'Call', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
    this.logError.set('');
    this.showLogModal.set(true);
  }

  onEntityTypeChange(): void {
    this.logForm.entityId = '';
  }

  async logActivity(): Promise<void> {
    if (!this.logForm.entityId || !this.logForm.notes.trim()) return;
    this.logging.set(true);
    this.logError.set('');
    try {
      const req = { type: this.logForm.type, notes: this.logForm.notes, occurredAt: this.logForm.occurredAt };
      if (this.logForm.entityType === 'lead') {
        await this.crmActivityService.logForLead(this.logForm.entityId, req);
      } else if (this.logForm.entityType === 'contact') {
        await this.crmActivityService.logForContact(this.logForm.entityId, req);
      } else {
        await this.crmActivityService.logForOpportunity(this.logForm.entityId, req);
      }
      this.toast.success('Activity logged.');
      this.showLogModal.set(false);
      await this.refresh();
    } catch {
      this.logError.set('Could not log this activity — please try again.');
    } finally {
      this.logging.set(false);
    }
  }

  activityIcon(type: string): IconName {
    switch (type) {
      case 'Call': return 'device-mobile';
      case 'Email': return 'inbox';
      case 'Meeting': return 'calendar';
      default: return 'clipboard-list';
    }
  }

  activityIconClasses(type: string): string {
    switch (type) {
      case 'Call': return 'bg-sky-500/10 text-sky-600 dark:text-sky-400';
      case 'Email': return 'bg-primary/10 text-primary';
      case 'Meeting': return 'bg-emerald-500/10 text-emerald-700 dark:text-emerald-400';
      default: return 'bg-amber-500/10 text-amber-600 dark:text-amber-400';
    }
  }

  entityRoute(activity: CrmActivity): string[] {
    if (activity.entityType === 'lead') return ['/crm/leads', activity.entityId];
    if (activity.entityType === 'contact') return ['/crm/contacts', activity.entityId];
    return ['/crm/opportunities', activity.entityId];
  }

  entityIcon(activity: CrmActivity): IconName {
    if (activity.entityType === 'lead') return 'user-circle';
    if (activity.entityType === 'contact') return 'users';
    return 'banknote';
  }
}
