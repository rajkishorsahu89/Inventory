import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { AuthService } from '../../../core/auth/auth.service';
import { OrgUser, UsersService } from '../../team/users.service';
import { Contact, ContactService } from '../contacts/contact.service';
import { EditOpportunityModalComponent } from './edit-opportunity-modal.component';
import { Activity, Opportunity, OpportunityService, StageExitCriteriaItem } from './opportunity.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';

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
  selector: 'app-opportunity-detail',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EditOpportunityModalComponent,
    EmptyStateComponent, IconComponent, ModalComponent, PageHeaderComponent, SelectComponent, SkeletonComponent,
    OrgCurrencyPipe],
  templateUrl: './opportunity-detail.component.html',
})
export class OpportunityDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly opportunityService = inject(OpportunityService);
  private readonly contactService = inject(ContactService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);
  private readonly auth = inject(AuthService);
  readonly orgCurrency = inject(OrgCurrencyService);

  readonly currentUserId = this.auth.userId;

  readonly activityTypeOptions = ACTIVITY_TYPE_OPTIONS;
  readonly id = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  editing = signal(false);
  opportunity = signal<Opportunity | null>(null);
  contacts = signal<Contact[]>([]);
  activities = signal<Activity[]>([]);
  users = signal<OrgUser[]>([]);
  reassigning = signal(false);

  readonly ownerOptions = signal<SelectOption[]>([{ value: '', label: 'Unassigned' }]);

  readonly openStages = ['Qualification', 'Proposal', 'Negotiation'];
  acting = signal(false);
  confirmAction = signal<'won' | 'lost' | 'advance' | null>(null);

  showExitCriteriaModal = signal(false);
  exitCriteriaItems = signal<StageExitCriteriaItem[]>([]);
  exitCriteriaChecked = signal<Set<string>>(new Set());
  loadingExitCriteria = signal(false);

  activeTab = signal<'activities' | 'notes'>('activities');
  activityTypeTab = signal('All');
  readonly ACTIVITY_TYPES = ['All', 'Call', 'Email', 'Meeting'];

  form = { type: 'Call', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
  logging = signal(false);

  noteText = '';
  savingNote = signal(false);

  editingNoteId = signal<string | null>(null);
  editingNoteText = signal('');
  savingEditNote = signal(false);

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

  isOpen(opportunity: Opportunity): boolean {
    return opportunity.stage !== 'Won' && opportunity.stage !== 'Lost';
  }

  stageIndex(stage: string): number {
    return this.openStages.indexOf(stage);
  }

  stageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
  }

  stepCircleClass(stepIdx: number, currentIdx: number): string {
    if (stepIdx < currentIdx) return 'flex size-8 shrink-0 items-center justify-center rounded-full bg-emerald-500 text-white';
    if (stepIdx === currentIdx) return 'flex size-8 shrink-0 items-center justify-center rounded-full bg-primary text-primary-fg';
    return 'flex size-8 shrink-0 items-center justify-center rounded-full border-2 border-border bg-surface-hover text-fg-muted';
  }

  stepLabelClass(stepIdx: number, currentIdx: number): string {
    if (stepIdx < currentIdx) return 'text-[11px] font-semibold text-emerald-600 dark:text-emerald-400';
    if (stepIdx === currentIdx) return 'text-[11px] font-semibold text-primary';
    return 'text-[11px] font-medium text-fg-subtle';
  }

  confirmLabel(): string {
    const a = this.confirmAction();
    if (a === 'won') return 'Mark as Won';
    if (a === 'lost') return 'Mark as Lost';
    return 'Advance Stage';
  }

  confirmMessage(): string {
    const title = this.opportunity()?.title ?? 'this deal';
    const a = this.confirmAction();
    if (a === 'won') return `Mark "${title}" as won? This closes the deal.`;
    if (a === 'lost') return `Mark "${title}" as lost? This closes the deal.`;
    return `Advance "${title}" to the next stage?`;
  }

  exitCriteriaAllRequiredChecked(): boolean {
    const checked = this.exitCriteriaChecked();
    return this.exitCriteriaItems()
      .filter(i => i.isRequired)
      .every(i => checked.has(i.id));
  }

  toggleExitCriteria(id: string): void {
    const next = new Set(this.exitCriteriaChecked());
    if (next.has(id)) next.delete(id); else next.add(id);
    this.exitCriteriaChecked.set(next);
  }

  async requestAdvanceStage(): Promise<void> {
    const opp = this.opportunity();
    if (!opp) return;
    this.loadingExitCriteria.set(true);
    try {
      const criteria = await this.opportunityService.getStageExitCriteria(opp.stage);
      if (criteria.length === 0) {
        this.confirmAction.set('advance');
      } else {
        this.exitCriteriaItems.set(criteria);
        this.exitCriteriaChecked.set(new Set());
        this.showExitCriteriaModal.set(true);
      }
    } catch {
      this.confirmAction.set('advance');
    } finally {
      this.loadingExitCriteria.set(false);
    }
  }

  async confirmAdvanceFromChecklist(): Promise<void> {
    this.showExitCriteriaModal.set(false);
    this.confirmAction.set('advance');
  }

  async executeConfirm(): Promise<void> {
    const a = this.confirmAction();
    const opp = this.opportunity();
    if (!a || !opp) return;
    this.confirmAction.set(null);
    this.acting.set(true);
    try {
      if (a === 'won') {
        await this.opportunityService.markWon(opp.id);
        this.toast.success('Marked as won!');
      } else if (a === 'lost') {
        await this.opportunityService.markLost(opp.id);
        this.toast.success('Marked as lost.');
      } else {
        await this.opportunityService.advanceStage(opp.id);
        this.toast.success('Stage advanced.');
      }
      await this.refresh();
    } catch {
      this.toast.error('Could not update this opportunity.');
    } finally {
      this.acting.set(false);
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

  noteAuthorName(note: Activity): string {
    const user = this.users().find(u => u.id === note.authorId);
    if (!user) return 'Unknown';
    return `${user.firstName} ${user.lastName}`;
  }

  noteAuthorInitials(note: Activity): string {
    const user = this.users().find(u => u.id === note.authorId);
    if (!user) return '?';
    return ((user.firstName[0] ?? '') + (user.lastName[0] ?? '')).toUpperCase();
  }

  startEditNote(note: Activity): void {
    this.editingNoteId.set(note.id);
    this.editingNoteText.set(note.notes);
  }

  cancelEditNote(): void {
    this.editingNoteId.set(null);
    this.editingNoteText.set('');
  }

  async saveEditNote(note: Activity): Promise<void> {
    const text = this.editingNoteText().trim();
    if (!text) return;
    this.savingEditNote.set(true);
    try {
      await this.opportunityService.updateNote(this.id, note.id, text);
      this.activities.update(list => list.map(a => a.id === note.id ? { ...a, notes: text } : a));
      this.editingNoteId.set(null);
      this.editingNoteText.set('');
      this.toast.success('Note updated.');
    } catch {
      this.toast.error('Could not update this note.');
    } finally {
      this.savingEditNote.set(false);
    }
  }

  async saveNote(): Promise<void> {
    const text = this.noteText.trim();
    if (!text) return;
    this.savingNote.set(true);
    try {
      await this.opportunityService.logActivity(this.id, {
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

  navigateToCreateSo(): void {
    const opp = this.opportunity();
    if (!opp) return;
    const contact = this.contacts().find(c => c.id === opp.contactId);
    this.router.navigate(['/sales/orders'], {
      queryParams: {
        createForCrm: '1',
        customerName: contact ? `${contact.firstName} ${contact.lastName}` : opp.title,
        customerEmail: contact?.email ?? '',
        customerPhone: contact?.phone ?? '',
        opportunityTitle: opp.title,
        estimatedValue: opp.estimatedValue,
      },
    });
  }
}
