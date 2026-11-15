import { DatePipe, NgClass } from '@angular/common';
import { Component, HostListener, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { AuthService } from '../../../core/auth/auth.service';
import { AiFeatureService } from '../../../core/ai-report/ai-feature.service';
import { AiReportService } from '../../../core/ai-report/ai-report.service';
import { OrgUser, UsersService } from '../../team/users.service';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';
import { ConvertLeadModalComponent } from './convert-lead-modal.component';
import { EditLeadModalComponent } from './edit-lead-modal.component';
import { Lead, LeadActivity, LeadBroadcast, LinkedOpportunity, LeadService } from './lead.service';
import { EmailSequence, EmailSequenceService, SequenceEnrollment } from '../sequences/email-sequence.service';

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

const PIPELINE_STAGES = [
  { status: 'New', label: 'New' },
  { status: 'Contacted', label: 'Contacted' },
  { status: 'Qualified', label: 'Qualified' },
  { status: 'Converted', label: 'Converted' },
];

const STAGE_ORDER = ['New', 'Contacted', 'Qualified', 'Converted'];

function toLocalDateTimeInputValue(date: Date): string {
  const pad = (n: number) => n.toString().padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

@Component({
  selector: 'app-lead-detail',
  standalone: true,
  imports: [
    DatePipe, FormsModule, NgClass, RouterLink,
    ConvertLeadModalComponent, EditLeadModalComponent, ModalComponent,
    BadgeComponent, ButtonComponent, CardComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent,
    OrgCurrencyPipe,
  ],
  templateUrl: './lead-detail.component.html',
})
export class LeadDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly leadService = inject(LeadService);
  private readonly sequenceService = inject(EmailSequenceService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);
  private readonly auth = inject(AuthService);
  readonly aiFeature = inject(AiFeatureService);
  private readonly aiReport = inject(AiReportService);
  readonly orgCurrency = inject(OrgCurrencyService);

  readonly activityTypeOptions = ACTIVITY_TYPE_OPTIONS;
  readonly pipelineStages = PIPELINE_STAGES;
  readonly id = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  converting = signal(false);
  editing = signal(false);
  acting = signal(false);
  showLogActivity = signal(false);
  showAddNote = signal(false);

  lead = signal<Lead | null>(null);
  activities = signal<LeadActivity[]>([]);
  users = signal<OrgUser[]>([]);
  linkedOpportunities = signal<LinkedOpportunity[]>([]);
  broadcasts = signal<LeadBroadcast[]>([]);
  reassigning = signal(false);

  followUpDate = signal('');
  savingFollowUp = signal(false);

  readonly ownerOptions = signal<SelectOption[]>([{ value: '', label: 'Unassigned' }]);

  showOwnerPicker = signal(false);
  ownerSearch = signal('');

  readonly currentOwner = computed(() => {
    const id = this.lead()?.ownerId;
    if (!id) return null;
    return this.ownerOptions().find(o => o.value === id) ?? null;
  });

  readonly filteredOwners = computed(() => {
    const q = this.ownerSearch().toLowerCase();
    return this.ownerOptions()
      .filter(o => o.value !== '')
      .filter(o => !q || o.label.toLowerCase().includes(q));
  });

  activeTab = signal<'activities' | 'notes'>('activities');
  activityTypeTab = signal('All');
  readonly ACTIVITY_TYPES = ['All', 'Call', 'Email', 'Meeting'];

  form = { type: 'Call', subject: '', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
  logging = signal(false);

  noteText = '';
  savingNote = signal(false);
  editingNoteId = signal<string | null>(null);
  editingNoteText = signal('');
  savingEditNote = signal(false);

  readonly currentUserId = this.auth.userId;

  enrollments = signal<SequenceEnrollment[]>([]);
  sequences = signal<EmailSequence[]>([]);
  showEnrollModal = signal(false);
  enrollSequenceId = '';
  enrolling = signal(false);
  enrollError = signal('');

  // AI next-action suggestions
  showAiPanel = signal(false);
  aiLoading = signal(false);
  aiSuggestions = signal<string[]>([]);
  aiSummary = signal('');

  async loadAiSuggestions(): Promise<void> {
    const lead = this.lead();
    if (!lead) return;
    this.showAiPanel.set(true);
    this.aiLoading.set(true);
    this.aiSuggestions.set([]);
    this.aiSummary.set('');
    try {
      const result = await this.aiReport.generateReport({
        moduleId: 'crm',
        templateLabel: 'lead_next_actions',
        prompt: 'Suggest the most effective next actions to move this lead forward in the pipeline.',
        context: {
          lead: {
            name: `${lead.firstName} ${lead.lastName}`,
            company: lead.company,
            status: lead.status,
            source: lead.source,
            email: lead.email,
            phone: lead.phone,
            createdAt: lead.createdAt,
          },
          recentActivities: this.activities().slice(0, 5).map(a => ({
            type: a.type,
            subject: a.subject,
            notes: a.notes,
            occurredAt: a.occurredAt,
          })),
        },
      });
      this.aiSuggestions.set(result.recommendations ?? []);
      this.aiSummary.set(result.summary ?? '');
    } catch {
      this.toast.error('Could not generate suggestions — check AI settings.');
    } finally {
      this.aiLoading.set(false);
    }
  }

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

  isPastStage(currentStatus: string, stageStatus: string): boolean {
    const ci = STAGE_ORDER.indexOf(currentStatus);
    const si = STAGE_ORDER.indexOf(stageStatus);
    if (ci === -1) return false;
    return ci > si;
  }

  relativeTime(dateStr: string): string {
    const diff = Date.now() - new Date(dateStr).getTime();
    const mins = Math.floor(diff / 60_000);
    if (mins < 1) return 'just now';
    if (mins < 60) return `${mins}m ago`;
    const hrs = Math.floor(mins / 60);
    if (hrs < 24) return `${hrs}h ago`;
    return new Date(dateStr).toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
  }

  readonly isFollowUpOverdue = computed(() => {
    const f = this.lead()?.followUpAt;
    if (!f) return false;
    return new Date(f) < new Date();
  });

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [lead, activities, users, enrollments, sequences, opportunities, broadcasts] = await Promise.all([
        this.leadService.getById(this.id),
        this.leadService.getActivities(this.id),
        this.usersService.getAll().catch(() => [] as OrgUser[]),
        this.sequenceService.getContactEnrollments('Lead', this.id).catch(() => [] as SequenceEnrollment[]),
        this.sequenceService.getAll().catch(() => [] as EmailSequence[]),
        this.leadService.getLinkedOpportunities(this.id).catch(() => [] as LinkedOpportunity[]),
        this.leadService.getBroadcasts(this.id).catch(() => [] as LeadBroadcast[]),
      ]);
      this.lead.set(lead);
      this.activities.set(activities);
      this.users.set(users);
      this.enrollments.set(enrollments);
      this.sequences.set(sequences);
      this.linkedOpportunities.set(opportunities);
      this.broadcasts.set(broadcasts);
      this.followUpDate.set(lead.followUpAt ? lead.followUpAt.slice(0, 16) : '');
      this.ownerOptions.set([
        { value: '', label: 'Unassigned' },
        ...users.map((u) => ({ value: u.id, label: `${u.firstName} ${u.lastName}` })),
      ]);
    } finally {
      this.loading.set(false);
    }
  }

  async saveFollowUp(): Promise<void> {
    this.savingFollowUp.set(true);
    try {
      const val = this.followUpDate();
      await this.leadService.setFollowUp(this.id, val ? new Date(val).toISOString() : null);
      this.toast.success(val ? 'Follow-up reminder set.' : 'Follow-up cleared.');
      await this.refresh();
    } catch {
      this.toast.error('Could not save follow-up reminder.');
    } finally {
      this.savingFollowUp.set(false);
    }
  }

  broadcastStatusTone(status: string): 'success' | 'danger' | 'neutral' {
    if (status === 'Sent') return 'success';
    if (status === 'Failed') return 'danger';
    return 'neutral';
  }

  opportunityStageTone(stage: string): 'success' | 'danger' | 'primary' | 'warning' | 'neutral' {
    const map: Record<string, 'success' | 'danger' | 'primary' | 'warning' | 'neutral'> = {
      Won: 'success', Lost: 'danger', Qualification: 'neutral', Proposal: 'primary', Negotiation: 'warning'
    };
    return map[stage] ?? 'neutral';
  }

  async openEnrollModal(): Promise<void> {
    this.enrollSequenceId = '';
    this.enrollError.set('');
    this.showEnrollModal.set(true);
  }

  async enrollLead(): Promise<void> {
    const seqId = this.enrollSequenceId;
    if (!seqId) { this.enrollError.set('Select a sequence.'); return; }
    this.enrolling.set(true);
    try {
      await this.sequenceService.enroll(seqId, 'Lead', this.id);
      this.toast.success('Enrolled in sequence.');
      this.showEnrollModal.set(false);
      this.enrollments.set(await this.sequenceService.getContactEnrollments('Lead', this.id));
    } catch {
      this.enrollError.set('Could not enroll — may already be active in this sequence.');
    } finally {
      this.enrolling.set(false);
    }
  }

  async unenrollLead(enrollment: SequenceEnrollment): Promise<void> {
    try {
      await this.sequenceService.unenroll(enrollment.sequenceId, enrollment.id);
      this.enrollments.update(list => list.filter(e => e.id !== enrollment.id));
      this.toast.success('Unenrolled.');
    } catch {
      this.toast.error('Could not unenroll.');
    }
  }

  enrollmentSequenceName(enrollment: SequenceEnrollment): string {
    return this.sequences().find(s => s.id === enrollment.sequenceId)?.name ?? 'Unknown sequence';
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

  async qualify(): Promise<void> {
    const lead = this.lead();
    if (!lead) return;
    this.acting.set(true);
    try {
      await this.leadService.qualify(lead.id);
      this.toast.success(`${lead.firstName} ${lead.lastName} qualified.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not qualify this lead.');
    } finally {
      this.acting.set(false);
    }
  }

  async disqualify(): Promise<void> {
    const lead = this.lead();
    if (!lead) return;
    this.acting.set(true);
    try {
      await this.leadService.disqualify(lead.id);
      this.toast.info(`${lead.firstName} ${lead.lastName} disqualified.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not disqualify this lead.');
    } finally {
      this.acting.set(false);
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
      this.showLogActivity.set(false);
      await this.refresh();
    } catch {
      this.toast.error(this.isEmailType() ? 'Could not send this email.' : 'Could not log this activity.');
    } finally {
      this.logging.set(false);
    }
  }

  async pickOwner(userId: string): Promise<void> {
    this.showOwnerPicker.set(false);
    this.ownerSearch.set('');
    await this.reassign(userId);
  }

  ownerInitials(fullName: string): string {
    return fullName.split(' ').map(w => w[0] ?? '').join('').slice(0, 2).toUpperCase();
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (this.showOwnerPicker() && !(event.target as Element | null)?.closest?.('[data-owner-picker]')) {
      this.showOwnerPicker.set(false);
      this.ownerSearch.set('');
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
      this.showAddNote.set(false);
      await this.refresh();
    } catch {
      this.toast.error('Could not save this note.');
    } finally {
      this.savingNote.set(false);
    }
  }

  startEditNote(activity: LeadActivity): void {
    this.editingNoteId.set(activity.id);
    this.editingNoteText.set(activity.notes);
  }

  cancelEditNote(): void {
    this.editingNoteId.set(null);
    this.editingNoteText.set('');
  }

  async saveEditNote(): Promise<void> {
    const id = this.editingNoteId();
    const text = this.editingNoteText().trim();
    if (!id || !text) return;
    this.savingEditNote.set(true);
    try {
      await this.leadService.updateNote(this.id, id, text);
      this.toast.success('Note updated.');
      this.cancelEditNote();
      await this.refresh();
    } catch {
      this.toast.error('Could not update this note.');
    } finally {
      this.savingEditNote.set(false);
    }
  }

  noteAuthorInitials(activity: LeadActivity): string {
    const user = this.users().find(u => u.id === activity.authorId);
    if (!user) return '?';
    return `${user.firstName[0] ?? ''}${user.lastName[0] ?? ''}`.toUpperCase();
  }

  noteAuthorName(activity: LeadActivity): string {
    const user = this.users().find(u => u.id === activity.authorId);
    return user ? `${user.firstName} ${user.lastName}` : 'Unknown';
  }
}
