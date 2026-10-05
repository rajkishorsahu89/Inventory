import { DatePipe } from '@angular/common';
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
import { OrgUser, UsersService } from '../../team/users.service';
import { ConvertLeadModalComponent } from './convert-lead-modal.component';
import { Lead, LeadActivity, LeadService } from './lead.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  New: 'neutral',
  Contacted: 'primary',
  Qualified: 'success',
  Unqualified: 'danger',
  Converted: 'warning',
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
  selector: 'app-lead-detail',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, ConvertLeadModalComponent, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, PageHeaderComponent, SelectComponent, SkeletonComponent,
  ],
  templateUrl: './lead-detail.component.html',
})
export class LeadDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly leadService = inject(LeadService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);

  readonly activityTypeOptions = ACTIVITY_TYPE_OPTIONS;
  readonly id = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  converting = signal(false);
  lead = signal<Lead | null>(null);
  activities = signal<LeadActivity[]>([]);
  users = signal<OrgUser[]>([]);
  reassigning = signal(false);

  readonly ownerOptions = signal<SelectOption[]>([{ value: '', label: 'Unassigned' }]);

  activeTab = signal<'activities' | 'notes'>('activities');

  form = { type: 'Call', subject: '', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
  logging = signal(false);

  noteText = '';
  savingNote = signal(false);

  readonly activityFeedItems = computed(() => this.activities().filter((a) => a.type !== 'Note'));
  readonly noteFeedItems = computed(() => this.activities().filter((a) => a.type === 'Note'));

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
      const [lead, activities, users] = await Promise.all([
        this.leadService.getById(this.id),
        this.leadService.getActivities(this.id),
        this.usersService.getAll().catch(() => [] as OrgUser[]),
      ]);
      this.lead.set(lead);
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

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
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

  async reassign(newOwnerId: string): Promise<void> {
    const lead = this.lead();
    if (!lead) return;

    this.reassigning.set(true);
    try {
      await this.leadService.reassign(lead.id, newOwnerId || null);
      this.lead.set({ ...lead, ownerId: newOwnerId || null });
      this.toast.success('Owner updated.');
    } catch {
      this.toast.error('Could not reassign this lead.');
    } finally {
      this.reassigning.set(false);
    }
  }

  async logActivity(): Promise<void> {
    if (!this.canSubmit()) return;

    this.logging.set(true);
    try {
      if (this.isEmailType()) {
        await this.leadService.sendEmail(this.id, { subject: this.form.subject.trim(), body: this.form.notes.trim() });
        this.toast.success('Email sent.');
      } else {
        await this.leadService.logActivity(this.id, {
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
      await this.leadService.logActivity(this.id, {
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
