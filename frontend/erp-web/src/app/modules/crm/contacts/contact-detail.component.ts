import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { EditContactModalComponent } from './edit-contact-modal.component';
import { Contact, ContactActivity, ContactService } from './contact.service';
import { Opportunity, OpportunityService } from '../opportunities/opportunity.service';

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
];

function toLocalDateTimeInputValue(date: Date): string {
  const pad = (n: number) => n.toString().padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

@Component({
  selector: 'app-contact-detail',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink, EditContactModalComponent,
    BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, PageHeaderComponent, SelectComponent, SkeletonComponent,
  ],
  templateUrl: './contact-detail.component.html',
})
export class ContactDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly contactService = inject(ContactService);
  private readonly opportunityService = inject(OpportunityService);
  private readonly toast = inject(ToastService);

  readonly activityTypeOptions = ACTIVITY_TYPE_OPTIONS;
  readonly id = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  editing = signal(false);
  contact = signal<Contact | null>(null);
  activities = signal<ContactActivity[]>([]);
  opportunities = signal<Opportunity[]>([]);

  readonly linkedOpportunities = computed(() => this.opportunities().filter((o) => o.contactId === this.id));

  activeTab = signal<'activities' | 'notes'>('activities');
  activityTypeTab = signal('All');
  readonly ACTIVITY_TYPES = ['All', 'Call', 'Email', 'Meeting'];

  form = { type: 'Call', subject: '', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
  logging = signal(false);

  noteText = '';
  savingNote = signal(false);

  readonly activityFeedItems = computed(() => this.activities().filter((a) => a.type !== 'Note'));
  readonly noteFeedItems = computed(() => this.activities().filter((a) => a.type === 'Note'));
  readonly filteredActivityFeedItems = computed(() => {
    const t = this.activityTypeTab();
    if (t === 'All') return this.activityFeedItems();
    return this.activityFeedItems().filter((a) => a.type === t);
  });
  readonly activityTypeCount = (type: string) =>
    type === 'All' ? this.activityFeedItems().length : this.activityFeedItems().filter((a) => a.type === type).length;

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
      const [contact, activities, opportunities] = await Promise.all([
        this.contactService.getById(this.id),
        this.contactService.getActivities(this.id),
        this.opportunityService.getAll(),
      ]);
      this.contact.set(contact);
      this.activities.set(activities);
      this.opportunities.set(opportunities);
    } finally {
      this.loading.set(false);
    }
  }

  stageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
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

  async saveNote(): Promise<void> {
    const text = this.noteText.trim();
    if (!text) return;
    this.savingNote.set(true);
    try {
      await this.contactService.logActivity(this.id, {
        type: 'Note',
        notes: text,
        occurredAt: new Date().toISOString(),
      });
      this.toast.success('Note saved.');
      this.noteText = '';
      await this.refresh();
    } catch {
      this.toast.error('Could not save this note.');
    } finally {
      this.savingNote.set(false);
    }
  }
}
