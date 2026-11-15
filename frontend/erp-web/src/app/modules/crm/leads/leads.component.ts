import { DatePipe } from '@angular/common';
import { Component, HostListener, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { AiInsightBarComponent } from '../../../shared/components/ai-insight-bar.component';
import { AuthService } from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import { OrgUser, UsersService } from '../../team/users.service';
import { ModalComponent } from '../../../shared/components/modal.component';
import { AddLeadModalComponent } from './add-lead-modal.component';
import { ConvertLeadModalComponent } from './convert-lead-modal.component';
import { EditLeadModalComponent } from './edit-lead-modal.component';
import { KanbanStatusChange, LeadsKanbanComponent } from './leads-kanban.component';
import { exportToCsv } from '../../../shared/utils/csv-export';
import { CreateLeadRequest, ImportLeadsResult, Lead, LeadService, LeadSource } from './lead.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  New: 'neutral',
  Contacted: 'primary',
  Qualified: 'success',
  Unqualified: 'danger',
  Converted: 'warning',
};

const PAGE_SIZE = 20;

@Component({
  selector: 'app-leads',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink,
    AiInsightBarComponent, AddLeadModalComponent, ConvertLeadModalComponent, EditLeadModalComponent, BadgeComponent, ButtonComponent, CardComponent, ModalComponent,
    EmptyStateComponent, IconComponent, LeadsKanbanComponent, PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './leads.component.html',
})
export class LeadsComponent implements OnInit {
  private readonly leadService = inject(LeadService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthService);

  leads = signal<Lead[]>([]);
  users = signal<OrgUser[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  reassigningId = signal<string | null>(null);
  addingLead = signal(false);
  editingLead = signal<Lead | null>(null);
  convertingLead = signal<Lead | null>(null);
  viewMode = signal<'table' | 'grouped' | 'kanban'>('table');
  collapsedGroups = signal<Set<string>>(new Set());

  selectedIds = signal<Set<string>>(new Set());
  bulkActing = signal(false);
  importing = signal(false);

  csvPreviewRows = signal<{ req: CreateLeadRequest; emailValid: boolean; missingName: boolean }[]>([]);
  showCsvPreview = signal(false);
  showColumnMapping = signal(false);
  csvImportResult = signal<ImportLeadsResult | null>(null);
  csvFile = signal<File | null>(null);
  csvHeaders = signal<string[]>([]);
  csvRawRows = signal<string[][]>([]);
  csvColumnMap = signal<Record<string, number>>({
    firstName: -1, lastName: -1, company: -1, email: -1, phone: -1, source: -1,
  });
  readonly csvValidCount = computed(() => this.csvPreviewRows().filter((r) => !r.missingName && r.emailValid).length);
  readonly csvInvalidCount = computed(() => this.csvPreviewRows().filter((r) => r.missingName || !r.emailValid).length);

  readonly csvFields: { key: string; label: string; required: boolean }[] = [
    { key: 'firstName', label: 'First Name', required: false },
    { key: 'lastName',  label: 'Last Name',  required: false },
    { key: 'company',   label: 'Company',    required: false },
    { key: 'email',     label: 'Email',      required: false },
    { key: 'phone',     label: 'Phone',      required: false },
    { key: 'source',    label: 'Source',     required: false },
  ];

  openPickerLead = signal<Lead | null>(null);
  ownerPickerSearch = signal('');
  ownerPickerPos = signal<{ top: number; left: number }>({ top: 0, left: 0 });

  readonly filteredOwnerOptions = computed(() => {
    const q = this.ownerPickerSearch().toLowerCase();
    return this.ownerOptions().filter(o => !q || o.label.toLowerCase().includes(q));
  });

  search = signal('');
  mineOnly = signal(false);
  sort = signal<SortState | null>({ key: 'name', direction: 'asc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  readonly newCount = computed(() => this.leads().filter((l) => l.status === 'New').length);
  readonly contactedCount = computed(() => this.leads().filter((l) => l.status === 'Contacted').length);
  readonly qualifiedCount = computed(() => this.leads().filter((l) => l.status === 'Qualified').length);
  readonly convertedCount = computed(() => this.leads().filter((l) => l.status === 'Converted').length);

  readonly thisMonthCount = computed(() => {
    const start = new Date();
    start.setDate(1);
    start.setHours(0, 0, 0, 0);
    return this.leads().filter((l) => new Date(l.createdAt) >= start).length;
  });

  readonly qualificationRate = computed(() => {
    const total = this.leads().filter((l) => l.status !== 'Unqualified').length || 1;
    return Math.round(((this.qualifiedCount() + this.convertedCount()) / total) * 100);
  });

  readonly insightTitle = computed(() =>
    `Lead Intelligence · ${this.leads().length} lead${this.leads().length !== 1 ? 's' : ''} tracked`
  );

  readonly insightBody = computed(() => {
    const open = this.leads().filter((l) => l.status !== 'Converted' && l.status !== 'Unqualified').length;
    return `${open} active · ${this.qualifiedCount()} qualified and ready to convert · ${this.newCount()} new and uncontacted · ${this.qualificationRate()}% qualification rate`;
  });

  readonly insightChips = computed(() => [
    `${this.qualifiedCount()} qualified`,
    `${this.qualificationRate()}% rate`,
    `${this.newCount()} uncontacted`,
    `${this.contactedCount()} contacted`,
  ]);

  readonly GROUPED_STATUSES = [
    { status: 'New',         dotClass: 'bg-fg-muted',    headerClass: 'text-fg-muted',                          countClass: 'bg-surface-hover text-fg-muted' },
    { status: 'Contacted',   dotClass: 'bg-primary',     headerClass: 'text-primary',                           countClass: 'bg-primary/10 text-primary' },
    { status: 'Qualified',   dotClass: 'bg-emerald-500', headerClass: 'text-emerald-700 dark:text-emerald-400', countClass: 'bg-emerald-500/10 text-emerald-700 dark:text-emerald-400' },
    { status: 'Converted',   dotClass: 'bg-amber-500',   headerClass: 'text-amber-600 dark:text-amber-400',    countClass: 'bg-amber-500/10 text-amber-600 dark:text-amber-400' },
    { status: 'Unqualified', dotClass: 'bg-red-500',     headerClass: 'text-red-600 dark:text-red-400',        countClass: 'bg-red-500/10 text-red-600 dark:text-red-400' },
  ];

  readonly groupedLeads = computed(() => {
    const leads = this.filteredLeads();
    return this.GROUPED_STATUSES
      .map((group) => ({ ...group, leads: leads.filter((l) => l.status === group.status) }))
      .filter((g) => g.leads.length > 0);
  });

  readonly PIPELINE_STATUSES = [
    { status: 'New',       label: 'NEW',       dotClass: 'bg-fg-muted',     badgeClass: 'bg-surface-hover text-fg-muted' },
    { status: 'Contacted', label: 'CONTACTED', dotClass: 'bg-primary',      badgeClass: 'bg-primary/10 text-primary' },
    { status: 'Qualified', label: 'QUALIFIED', dotClass: 'bg-emerald-500',  badgeClass: 'bg-emerald-500/10 text-emerald-700 dark:text-emerald-400' },
    { status: 'Converted', label: 'CONVERTED', dotClass: 'bg-amber-500',    badgeClass: 'bg-amber-500/10 text-amber-600 dark:text-amber-400' },
  ];

  readonly pipelineColumns = computed(() =>
    this.PIPELINE_STATUSES.map((col) => ({
      ...col,
      preview: this.leads().filter((l) => l.status === col.status).slice(0, 4),
      total: this.leads().filter((l) => l.status === col.status).length,
    })),
  );

  readonly leadSourceBreakdown = computed(() => {
    const total = this.leads().length || 1;
    const map = new Map<string, number>();
    for (const lead of this.leads()) map.set(lead.source, (map.get(lead.source) ?? 0) + 1);
    const dotColors: Record<string, string> = {
      Website: 'bg-primary', Referral: 'bg-emerald-500', ColdCall: 'bg-amber-500', Other: 'bg-violet-500',
    };
    return Array.from(map.entries())
      .sort((a, b) => b[1] - a[1])
      .map(([source, count]) => ({
        label: source === 'ColdCall' ? 'Cold Call' : source,
        source,
        count,
        pct: Math.round((count / total) * 100),
        dotClass: dotColors[source] ?? 'bg-fg-muted',
      }));
  });

  readonly ownerOptions = computed(() => [
    { value: '', label: 'Unassigned' },
    ...this.users().map((u) => ({ value: u.id, label: `${u.firstName} ${u.lastName}` })),
  ]);

  readonly allPageSelected = computed(() => {
    const paged = this.pagedLeads();
    return paged.length > 0 && paged.every((l) => this.selectedIds().has(l.id));
  });

  readonly somePageSelected = computed(() => this.selectedIds().size > 0);

  filteredLeads = computed(() => {
    const term = this.search().trim().toLowerCase();
    const mine = this.mineOnly();
    const myUserId = this.auth.userId();
    return this.leads().filter((l) => {
      if (mine && l.ownerId !== myUserId) return false;
      if (!term) return true;
      const haystack = `${l.firstName} ${l.lastName} ${l.company} ${l.email} ${l.source}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  sortedLeads = computed(() => {
    const state = this.sort();
    const list = [...this.filteredLeads()];
    if (!state) return list;

    const direction = state.direction === 'asc' ? 1 : -1;
    return list.sort((a, b) => {
      const left = this.sortValue(a, state.key);
      const right = this.sortValue(b, state.key);
      if (left < right) return -1 * direction;
      if (left > right) return 1 * direction;
      return 0;
    });
  });

  pagedLeads = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedLeads().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredLeads();
      this.page.set(1);
    });
  }

  leadScore(lead: Lead): number {
    const sourceScore: Record<string, number> = { Referral: 25, Website: 20, ColdCall: 15, Other: 10 };
    const statusScore: Record<string, number> = { Qualified: 40, Contacted: 25, New: 15, Converted: 20, Unqualified: 5 };
    const days = Math.floor((Date.now() - new Date(lead.createdAt).getTime()) / 86_400_000);
    const recency = days < 7 ? 35 : days < 14 ? 28 : days < 30 ? 21 : days < 60 ? 14 : days < 90 ? 7 : 0;
    return Math.min(100, (sourceScore[lead.source] ?? 10) + (statusScore[lead.status] ?? 10) + recency);
  }

  scoreClass(score: number): string {
    if (score >= 81) return 'bg-emerald-100 text-emerald-700 dark:bg-emerald-900/40 dark:text-emerald-400';
    if (score >= 61) return 'bg-primary/10 text-primary';
    if (score >= 31) return 'bg-amber-100 text-amber-700 dark:bg-amber-900/40 dark:text-amber-400';
    return 'bg-red-100 text-red-600 dark:bg-red-900/40 dark:text-red-400';
  }

  scoreLabel(score: number): string {
    if (score >= 81) return 'Hot';
    if (score >= 61) return 'Warm';
    if (score >= 31) return 'Cool';
    return 'Cold';
  }

  private sortValue(lead: Lead, key: string): string | number {
    switch (key) {
      case 'name':
        return `${lead.firstName} ${lead.lastName}`.toLowerCase();
      case 'company':
        return lead.company.toLowerCase();
      case 'email':
        return lead.email.toLowerCase();
      case 'source':
        return lead.source.toLowerCase();
      case 'status':
        return lead.status;
      case 'score':
        return this.leadScore(lead);
      default:
        return '';
    }
  }

  onSort(state: SortState): void {
    this.sort.set(state);
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [leads, users] = await Promise.all([this.leadService.getAll(), this.usersService.getAll().catch(() => [] as OrgUser[])]);
      this.leads.set(leads);
      this.users.set(users);
    } finally {
      this.loading.set(false);
    }
  }

  ownerName(lead: Lead): string {
    if (!lead.ownerId) return 'Unassigned';
    const user = this.users().find((u) => u.id === lead.ownerId);
    return user ? `${user.firstName} ${user.lastName}` : 'Unassigned';
  }

  async reassign(lead: Lead, newOwnerId: string): Promise<void> {
    this.reassigningId.set(lead.id);
    try {
      await this.leadService.reassign(lead.id, newOwnerId || null);
      this.leads.update((list) => list.map((l) => (l.id === lead.id ? { ...l, ownerId: newOwnerId || null } : l)));
      this.toast.success(`Reassigned ${lead.firstName} ${lead.lastName}.`);
    } catch {
      this.toast.error('Could not reassign this lead.');
    } finally {
      this.reassigningId.set(null);
    }
  }

  async qualify(lead: Lead): Promise<void> {
    this.actingId.set(lead.id);
    try {
      await this.leadService.qualify(lead.id);
      this.toast.success(`${lead.firstName} ${lead.lastName} marked as qualified.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not qualify this lead.');
    } finally {
      this.actingId.set(null);
    }
  }

  async disqualify(lead: Lead): Promise<void> {
    this.actingId.set(lead.id);
    try {
      await this.leadService.disqualify(lead.id);
      this.toast.info(`${lead.firstName} ${lead.lastName} marked as unqualified.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not disqualify this lead.');
    } finally {
      this.actingId.set(null);
    }
  }

  toggleGroup(status: string): void {
    this.collapsedGroups.update((set) => {
      const next = new Set(set);
      if (next.has(status)) next.delete(status);
      else next.add(status);
      return next;
    });
  }

  isGroupCollapsed(status: string): boolean {
    return this.collapsedGroups().has(status);
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  toggleSelect(id: string): void {
    this.selectedIds.update((set) => {
      const next = new Set(set);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  }

  toggleSelectAll(): void {
    const paged = this.pagedLeads();
    const allSelected = this.allPageSelected();
    this.selectedIds.update((set) => {
      const next = new Set(set);
      if (allSelected) paged.forEach((l) => next.delete(l.id));
      else paged.forEach((l) => next.add(l.id));
      return next;
    });
  }

  clearSelection(): void {
    this.selectedIds.set(new Set());
  }

  openOwnerPicker(lead: Lead, event: MouseEvent): void {
    event.stopPropagation();
    if (this.openPickerLead()?.id === lead.id) {
      this.openPickerLead.set(null);
      return;
    }
    const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
    const popupH = 280; // approx height: search bar ~50 + list ~230
    const popupW = 224; // w-56
    const spaceBelow = window.innerHeight - rect.bottom;
    const top = spaceBelow >= popupH ? rect.bottom + 4 : rect.top - popupH - 4;
    const left = Math.min(rect.left, window.innerWidth - popupW - 8);
    this.ownerPickerPos.set({ top, left });
    this.openPickerLead.set(lead);
    this.ownerPickerSearch.set('');
  }

  async pickOwner(userId: string): Promise<void> {
    const lead = this.openPickerLead();
    if (!lead) return;
    this.openPickerLead.set(null);
    this.ownerPickerSearch.set('');
    await this.reassign(lead, userId);
  }

  ownerInitials(name: string): string {
    return name.split(' ').map(w => w[0] ?? '').join('').slice(0, 2).toUpperCase();
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (this.openPickerLead() &&
        !(event.target as Element | null)?.closest?.('[data-owner-picker-popup]') &&
        !(event.target as Element | null)?.closest?.('[data-owner-btn]')) {
      this.openPickerLead.set(null);
      this.ownerPickerSearch.set('');
    }
  }

  async bulkQualify(): Promise<void> {
    const ids = [...this.selectedIds()];
    this.bulkActing.set(true);
    try {
      await Promise.allSettled(ids.map((id) => this.leadService.qualify(id)));
      this.toast.success(`${ids.length} lead${ids.length !== 1 ? 's' : ''} qualified.`);
      this.clearSelection();
      await this.refresh();
    } finally {
      this.bulkActing.set(false);
    }
  }

  async bulkDisqualify(): Promise<void> {
    const ids = [...this.selectedIds()];
    this.bulkActing.set(true);
    try {
      await Promise.allSettled(ids.map((id) => this.leadService.disqualify(id)));
      this.toast.info(`${ids.length} lead${ids.length !== 1 ? 's' : ''} disqualified.`);
      this.clearSelection();
      await this.refresh();
    } finally {
      this.bulkActing.set(false);
    }
  }

  async bulkReassign(newOwnerId: string): Promise<void> {
    const ids = [...this.selectedIds()];
    this.bulkActing.set(true);
    try {
      await Promise.allSettled(ids.map((id) => this.leadService.reassign(id, newOwnerId || null)));
      this.toast.success(`${ids.length} lead${ids.length !== 1 ? 's' : ''} reassigned.`);
      this.clearSelection();
      await this.refresh();
    } finally {
      this.bulkActing.set(false);
    }
  }

  async importCsv(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;

    try {
      const text = await file.text();
      const allRows = text.split(/\r?\n/).map((r) =>
        r.split(',').map((c) => c.trim().replace(/^"|"$/g, ''))
      );
      const [header, ...dataRows] = allRows;
      const nonEmpty = dataRows.filter((r) => r.some((c) => !!c));
      if (!header?.length || nonEmpty.length === 0) { this.toast.error('No rows found in CSV.'); return; }

      this.csvHeaders.set(header);
      this.csvRawRows.set(nonEmpty);
      this.csvFile.set(file);
      this.csvImportResult.set(null);

      // Auto-map by common header names
      const autoMap: Record<string, string[]> = {
        firstName: ['first name', 'firstname', 'first', 'fname', 'given name'],
        lastName:  ['last name',  'lastname',  'last',  'lname', 'surname', 'family name'],
        company:   ['company', 'organisation', 'organization', 'company name', 'business'],
        email:     ['email', 'email address', 'e-mail'],
        phone:     ['phone', 'phone number', 'mobile', 'cell', 'telephone'],
        source:    ['source', 'lead source'],
      };
      const mapped: Record<string, number> = { firstName: -1, lastName: -1, company: -1, email: -1, phone: -1, source: -1 };
      header.forEach((h, idx) => {
        const hl = h.toLowerCase();
        for (const [field, aliases] of Object.entries(autoMap)) {
          if (aliases.includes(hl) && mapped[field] === -1) mapped[field] = idx;
        }
      });
      this.csvColumnMap.set(mapped);
      this.showColumnMapping.set(true);
    } catch {
      this.toast.error('Could not read the CSV file.');
    }
  }

  confirmColumnMap(): void {
    const map = this.csvColumnMap();
    const rows = this.csvRawRows();
    const VALID_SOURCES: LeadSource[] = ['Website', 'Referral', 'ColdCall', 'Other'];
    const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

    const preview: { req: CreateLeadRequest; emailValid: boolean; missingName: boolean }[] = [];
    for (const row of rows) {
      const get = (key: string) => map[key] >= 0 ? (row[map[key]] ?? '').trim() : '';
      const source = get('source') as LeadSource;
      const req: CreateLeadRequest = {
        firstName: get('firstName'),
        lastName:  get('lastName'),
        company:   get('company'),
        email:     get('email'),
        phone:     get('phone') || null,
        source:    VALID_SOURCES.includes(source) ? source : 'Other',
      };
      preview.push({
        req,
        emailValid: !req.email || EMAIL_RE.test(req.email),
        missingName: !req.firstName.trim() && !req.lastName.trim(),
      });
    }

    if (preview.length === 0) { this.toast.error('No rows could be mapped.'); return; }
    this.csvPreviewRows.set(preview);
    this.showColumnMapping.set(false);
    this.showCsvPreview.set(true);
  }

  updateColumnMap(field: string, idx: number): void {
    this.csvColumnMap.update((m) => ({ ...m, [field]: idx }));
  }

  async confirmCsvImport(): Promise<void> {
    const file = this.csvFile();
    if (!file) return;
    this.importing.set(true);
    try {
      const result = await this.leadService.importFile(file);
      this.csvImportResult.set(result);
      if (result.imported > 0) {
        this.toast.success(`Imported ${result.imported} lead${result.imported !== 1 ? 's' : ''}${result.skipped > 0 ? ` (${result.skipped} skipped)` : ''}.`);
        await this.refresh();
      } else {
        this.toast.error('Import failed — no rows could be saved.');
      }
      this.showCsvPreview.set(false);
    } catch {
      this.toast.error('Import failed. Please check the file and try again.');
      this.showCsvPreview.set(false);
    } finally {
      this.importing.set(false);
      this.csvFile.set(null);
    }
  }

  exportCsv(): void {
    exportToCsv('leads.csv', this.filteredLeads().map(l => ({
      'First Name': l.firstName,
      'Last Name': l.lastName,
      Company: l.company ?? '',
      Email: l.email ?? '',
      Phone: l.phone ?? '',
      Source: l.source,
      Status: l.status,
      Owner: this.ownerName(l),
      'Created At': l.createdAt.slice(0, 10),
    })));
  }

  async onKanbanStatusChange(change: KanbanStatusChange): Promise<void> {
    // Optimistically update the local list
    this.leads.update((list) =>
      list.map((l) => l.id === change.leadId ? { ...l, status: change.newStatus } : l)
    );
    try {
      switch (change.newStatus) {
        case 'Contacted':  await this.leadService.markContacted(change.leadId); break;
        case 'Qualified':  await this.leadService.qualify(change.leadId); break;
        case 'Unqualified': await this.leadService.disqualify(change.leadId); break;
        default: break;
      }
    } catch {
      this.toast.error('Could not update lead status. Please try again.');
      await this.refresh();
    }
  }
}
