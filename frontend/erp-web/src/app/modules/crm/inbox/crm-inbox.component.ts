import { DatePipe } from '@angular/common';
import { Component, OnInit, OnDestroy, ElementRef, HostListener, ViewChild, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { AuthService } from '../../../core/auth/auth.service';
import { ConversationDto, ConversationDetailDto, ConversationService, ConversationProfileDto, WhatsAppTemplateDto, ConversationLabelDto, AgentDto, MessageSearchResultDto, AgentWorkloadDto } from './conversation.service';
import { InboxRealtimeService } from './inbox-realtime.service';
import { CannedResponsesService, CannedResponseDto } from './canned-responses.service';
import { InboxStateService } from './inbox-state.service';
import { ContactService, Contact } from '../contacts/contact.service';
import { LeadService, Lead } from '../leads/lead.service';

export type ChannelFilter = 'all' | 'WhatsApp' | 'Email' | 'Instagram';
export type AssignFilter = 'all' | 'mine';
export type StatusFilter = 'all' | 'Open' | 'Pending' | 'Closed' | 'Snoozed';

@Component({
  selector: 'app-crm-inbox',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, ButtonComponent, IconComponent, SkeletonComponent],
  templateUrl: './crm-inbox.component.html',
})
export class CrmInboxComponent implements OnInit, OnDestroy {
  private readonly conversationService = inject(ConversationService);
  private readonly cannedResponsesService = inject(CannedResponsesService);
  private readonly realtime = inject(InboxRealtimeService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly inboxState = inject(InboxStateService);
  private readonly contactService = inject(ContactService);
  private readonly leadService = inject(LeadService);

  readonly channelFilter = signal<ChannelFilter>(
    (() => {
      const s = localStorage.getItem('crm-inbox-channel') as ChannelFilter;
      return ['all', 'WhatsApp', 'Email', 'Instagram'].includes(s) ? s : 'all';
    })()
  );
  readonly assignFilter = signal<AssignFilter>('all');
  readonly statusFilter = signal<StatusFilter>('all');
  readonly searchQuery = signal('');
  readonly activeId = signal<string | null>(null);
  readonly replyText = signal('');
  readonly loading = signal(true);
  readonly sending = signal(false);
  readonly closing = signal(false);
  readonly linking = signal(false);
  readonly showCanned = signal(false);
  readonly cannedSearch = signal('');
  readonly isNote = signal(false);
  readonly showTemplates = signal(false);
  readonly templateSearch = signal('');
  readonly showLinkModal = signal(false);
  readonly linkContactId = signal('');
  readonly linkLeadId = signal('');
  readonly allContacts = signal<Contact[]>([]);
  readonly allLeads = signal<Lead[]>([]);
  readonly contactSearch = signal('');
  readonly leadSearch = signal('');
  readonly selectedContactName = signal('');
  readonly selectedLeadName = signal('');
  readonly showContactResults = signal(false);
  readonly showLeadResults = signal(false);
  readonly showProfile = signal(false);
  readonly profile = signal<ConversationProfileDto | null>(null);
  readonly loadingProfile = signal(false);
  readonly bulkMode = signal(false);
  readonly selectedIds = signal<Set<string>>(new Set());
  readonly bulking = signal(false);
  readonly pendingAttachmentUrl = signal<string | null>(null);
  readonly pendingAttachmentType = signal<string | null>(null);
  readonly pendingAttachmentName = signal<string | null>(null);
  readonly uploading = signal(false);
  readonly reopening = signal(false);
  readonly showDeleteConfirm = signal(false);
  readonly deleting = signal(false);

  // New outbound conversation
  readonly showNewConvModal = signal(false);
  readonly newConvChannel = signal<'WhatsApp' | 'Email' | 'Instagram'>('WhatsApp');
  readonly newConvExternalId = signal('');
  readonly newConvContactName = signal('');
  readonly newConvBody = signal('');
  readonly startingConv = signal(false);

  // Agent workload
  readonly showWorkload = signal(false);
  readonly workloadData = signal<AgentWorkloadDto[]>([]);
  readonly loadingWorkload = signal(false);

  // Merge
  readonly showMergeModal = signal(false);
  readonly mergeSearch = signal('');
  readonly merging = signal(false);

  // Snooze
  readonly showSnoozeMenu = signal(false);
  readonly snoozing = signal(false);

  // Attachment preview modal
  readonly showAttachmentModal = signal(false);
  readonly attachmentPreviewUrl = signal<string | null>(null);
  readonly attachmentPreviewType = signal<string | null>(null);

  readonly filteredContacts = computed(() => {
    const q = this.contactSearch().toLowerCase().trim();
    if (!q) return this.allContacts().slice(0, 8);
    return this.allContacts()
      .filter(c => `${c.firstName} ${c.lastName}`.toLowerCase().includes(q) || (c.email ?? '').toLowerCase().includes(q) || (c.phone ?? '').toLowerCase().includes(q))
      .slice(0, 8);
  });

  readonly filteredLeads = computed(() => {
    const q = this.leadSearch().toLowerCase().trim();
    if (!q) return this.allLeads().slice(0, 8);
    return this.allLeads()
      .filter(l => `${l.firstName} ${l.lastName}`.toLowerCase().includes(q) || (l.email ?? '').toLowerCase().includes(q) || (l.company ?? '').toLowerCase().includes(q))
      .slice(0, 8);
  });

  readonly mergeTargets = computed(() => {
    const q = this.mergeSearch().toLowerCase();
    const activeId = this.activeId();
    return this.conversations().filter(c =>
      c.id !== activeId &&
      c.status !== 'Closed' &&
      (!q || c.contactName.toLowerCase().includes(q) || c.externalId.toLowerCase().includes(q))
    );
  });

  // Typing indicator
  readonly typingText = signal<string | null>(null);
  private typingTimeout: ReturnType<typeof setTimeout> | null = null;
  private typingDebounce: ReturnType<typeof setTimeout> | null = null;

  // Mobile sidebar
  readonly showSidebar = signal(true);

  // Labels
  readonly labels = signal<ConversationLabelDto[]>([]);
  readonly labelFilter = signal<string | null>(null);
  readonly showLabelPanel = signal(false);
  readonly editingLabel = signal<ConversationLabelDto | null>(null);
  readonly newLabelName = signal('');
  readonly newLabelColor = signal('#6366f1');

  // Agents
  readonly agents = signal<AgentDto[]>([]);
  readonly showAgentDropdown = signal(false);
  readonly agentSearch = signal('');

  // Message search
  readonly showMessageSearch = signal(false);
  readonly messageSearchQuery = signal('');
  readonly messageSearchResults = signal<MessageSearchResultDto[]>([]);
  readonly searchingMessages = signal(false);
  private messageSearchDebounce: ReturnType<typeof setTimeout> | null = null;

  // CSAT
  readonly showCsatPanel = signal(false);
  readonly csatHover = signal(0);

  readonly conversations = signal<ConversationDto[]>([]);
  readonly activeDetail = signal<ConversationDetailDto | null>(null);
  readonly loadingDetail = signal(false);
  readonly cannedResponses = signal<CannedResponseDto[]>([]);
  readonly templates = signal<WhatsAppTemplateDto[]>([]);

  @ViewChild('messagesEl') private messagesEl?: ElementRef<HTMLElement>;

  readonly currentUserId = computed(() => this.auth.userId() ?? '');
  readonly currentUserName = computed(() => {
    const c = this.auth.claims();
    return c ? ((c['given_name'] as string ?? '') + ' ' + (c['family_name'] as string ?? '')).trim() || 'Me' : 'Me';
  });

  readonly filtered = computed(() => {
    let list = this.conversations();
    const ch = this.channelFilter();
    const af = this.assignFilter();
    const lf = this.labelFilter();
    const sf = this.statusFilter();
    const now = new Date();
    if (ch !== 'all') list = list.filter(c => c.channel === ch);
    if (af === 'mine') list = list.filter(c => c.assignedAgentId === this.currentUserId());
    if (lf) list = list.filter(c => c.labels?.some(l => l.id === lf));
    if (sf === 'Snoozed') {
      list = list.filter(c => c.snoozeUntil != null && new Date(c.snoozeUntil) > now);
    } else {
      list = list.filter(c => !(c.snoozeUntil != null && new Date(c.snoozeUntil) > now));
      if (sf !== 'all') list = list.filter(c => c.status === sf);
    }
    return list;
  });

  readonly filteredAgents = computed(() => {
    const q = this.agentSearch().toLowerCase();
    return this.agents().filter(a => a.name.toLowerCase().includes(q) || a.email.toLowerCase().includes(q));
  });

  readonly totalUnread = computed(() =>
    this.conversations().reduce((s, c) => s + c.unreadCount, 0),
  );

  readonly filteredCanned = computed(() => {
    const q = this.cannedSearch().toLowerCase();
    const ch = this.activeDetail()?.channel;
    return this.cannedResponses().filter(r =>
      (r.channel == null || r.channel === ch) &&
      (r.title.toLowerCase().includes(q) || r.body.toLowerCase().includes(q))
    );
  });

  readonly filteredTemplates = computed(() => {
    const q = this.templateSearch().toLowerCase();
    return this.templates().filter(t =>
      t.isActive && (t.name.toLowerCase().includes(q) || t.bodyText.toLowerCase().includes(q))
    );
  });

  private searchDebounce: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    effect(() => localStorage.setItem('crm-inbox-channel', this.channelFilter()));
    effect(() => this.inboxState.inboxUnreadCount.set(this.totalUnread()));
  }

  readonly channelTabs: { value: ChannelFilter; label: string }[] = [
    { value: 'all', label: 'All' },
    { value: 'WhatsApp', label: 'WhatsApp' },
    { value: 'Email', label: 'Email' },
    { value: 'Instagram', label: 'Instagram' },
  ];

  private readonly typingHandler = (data: { conversationId: string; agentName: string }) => {
    if (data.conversationId !== this.activeId()) return;
    this.typingText.set(`${data.agentName} is typing…`);
    if (this.typingTimeout) clearTimeout(this.typingTimeout);
    this.typingTimeout = setTimeout(() => this.typingText.set(null), 4000);
  };

  private readonly stoppedTypingHandler = (data: { conversationId: string }) => {
    if (data.conversationId !== this.activeId()) return;
    if (this.typingTimeout) clearTimeout(this.typingTimeout);
    this.typingText.set(null);
  };

  private readonly conversationUpdatedHandler = (summary: ConversationDto) => {
    this.conversations.update(list => {
      const idx = list.findIndex(c => c.id === summary.id);
      if (idx >= 0) {
        const updated = [...list];
        updated[idx] = { ...updated[idx], ...summary };
        return updated;
      }
      return list;
    });
    if (this.activeId() === summary.id) {
      this.activeDetail.update(d => d ? { ...d, ...summary } : d);
    }
  };

  private readonly assignedHandler = (summary: ConversationDto) => {
    this.conversations.update(list => {
      const idx = list.findIndex(c => c.id === summary.id);
      if (idx >= 0) {
        const updated = [...list];
        updated[idx] = { ...updated[idx], ...summary };
        return updated;
      }
      return [summary, ...list];
    });
    this.toast.success(`Assigned to you: ${summary.contactName}`);
  };

  private readonly newMessageHandler = (detail: ConversationDetailDto) => {
    this.conversations.update(list => {
      const idx = list.findIndex(c => c.id === detail.id);
      const summary: ConversationDto = {
        id: detail.id, channel: detail.channel, status: detail.status,
        externalId: detail.externalId, contactName: detail.contactName,
        leadId: detail.leadId, contactId: detail.contactId,
        createdAt: detail.createdAt, lastMessageAt: detail.lastMessageAt,
        unreadCount: this.activeId() === detail.id ? 0 : (idx >= 0 ? list[idx].unreadCount + 1 : 1),
        lastMessagePreview: detail.messages.at(-1)?.body ?? '',
        assignedAgentId: detail.assignedAgentId,
        assignedAgentName: detail.assignedAgentName,
      };
      if (idx >= 0) {
        const updated = [...list];
        updated.splice(idx, 1);
        return [summary, ...updated];
      }
      return [summary, ...list];
    });

    if (this.activeId() === detail.id) {
      this.activeDetail.set(detail);
      this.scrollToBottom();
    }
  };

  private scrollToBottom(): void {
    setTimeout(() => {
      const el = this.messagesEl?.nativeElement;
      if (el) el.scrollTop = el.scrollHeight;
    }, 50);
  }

  async ngOnInit(): Promise<void> {
    const token = this.auth.token();
    if (token) this.realtime.connect(token);
    this.realtime.onNewMessage(this.newMessageHandler);
    this.realtime.onConversationUpdated(this.conversationUpdatedHandler);
    this.realtime.onConversationAssigned(this.assignedHandler);
    this.realtime.onAgentTyping(this.typingHandler);
    this.realtime.onAgentStoppedTyping(this.stoppedTypingHandler);

    await Promise.all([this.loadConversations(), this.loadCannedResponses(), this.loadLabels()]);
  }

  ngOnDestroy(): void {
    this.realtime.offNewMessage(this.newMessageHandler);
    this.realtime.offConversationUpdated(this.conversationUpdatedHandler);
    this.realtime.offConversationAssigned(this.assignedHandler);
    this.realtime.offAgentTyping(this.typingHandler);
    this.realtime.offAgentStoppedTyping(this.stoppedTypingHandler);
    if (this.searchDebounce) clearTimeout(this.searchDebounce);
    if (this.messageSearchDebounce) clearTimeout(this.messageSearchDebounce);
    if (this.typingTimeout) clearTimeout(this.typingTimeout);
    if (this.typingDebounce) clearTimeout(this.typingDebounce);
  }

  async loadConversations(): Promise<void> {
    this.loading.set(true);
    try {
      const list = await this.conversationService.getAll(this.searchQuery() || undefined);
      this.conversations.set(list);
      if (list.length > 0 && !this.activeId()) {
        await this.selectConversation(list[0].id);
      }
    } catch {
      this.toast.error('Could not load conversations.');
    } finally {
      this.loading.set(false);
    }
  }

  async loadCannedResponses(): Promise<void> {
    try {
      this.cannedResponses.set(await this.cannedResponsesService.getAll());
    } catch { /* non-critical */ }
  }

  async loadLabels(): Promise<void> {
    try {
      this.labels.set(await this.conversationService.getLabels());
    } catch { /* non-critical */ }
  }

  async createLabel(): Promise<void> {
    const name = this.newLabelName().trim();
    if (!name) return;
    try {
      const created = await this.conversationService.upsertLabel(null, name, this.newLabelColor());
      this.labels.update(list => [...list, created].sort((a, b) => a.name.localeCompare(b.name)));
      this.newLabelName.set('');
      this.newLabelColor.set('#6366f1');
    } catch {
      this.toast.error('Could not create label.');
    }
  }

  async saveLabelEdit(): Promise<void> {
    const label = this.editingLabel();
    if (!label) return;
    try {
      const updated = await this.conversationService.upsertLabel(label.id, label.name, label.color);
      this.labels.update(list => list.map(l => l.id === updated.id ? updated : l));
      this.editingLabel.set(null);
    } catch {
      this.toast.error('Could not update label.');
    }
  }

  async deleteLabel(id: string): Promise<void> {
    try {
      await this.conversationService.deleteLabel(id);
      this.labels.update(list => list.filter(l => l.id !== id));
      this.activeDetail.update(d => d ? { ...d, labels: (d.labels ?? []).filter(l => l.id !== id) } : d);
      this.conversations.update(list => list.map(c => ({ ...c, labels: (c.labels ?? []).filter(l => l.id !== id) })));
      if (this.labelFilter() === id) this.labelFilter.set(null);
    } catch {
      this.toast.error('Could not delete label.');
    }
  }

  async loadAgents(): Promise<void> {
    try {
      this.agents.set(await this.conversationService.getAgents());
    } catch { /* non-critical */ }
  }

  async toggleLabel(labelId: string): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    const detail = this.activeDetail();
    const hasLabel = detail?.labels?.some(l => l.id === labelId);
    try {
      if (hasLabel) {
        await this.conversationService.removeLabel(id, labelId);
        this.activeDetail.update(d => d ? { ...d, labels: (d.labels ?? []).filter(l => l.id !== labelId) } : d);
        this.conversations.update(list => list.map(c => c.id === id ? { ...c, labels: (c.labels ?? []).filter(l => l.id !== labelId) } : c));
      } else {
        await this.conversationService.addLabel(id, labelId);
        const label = this.labels().find(l => l.id === labelId);
        if (label) {
          this.activeDetail.update(d => d ? { ...d, labels: [...(d.labels ?? []), label] } : d);
          this.conversations.update(list => list.map(c => c.id === id ? { ...c, labels: [...(c.labels ?? []), label] } : c));
        }
      }
    } catch {
      this.toast.error('Could not update label.');
    }
  }

  async assignToAgent(agent: AgentDto | null): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    this.showAgentDropdown.set(false);
    this.agentSearch.set('');
    try {
      await this.conversationService.assign(id, agent?.id ?? null, agent?.name ?? null);
      this.activeDetail.update(d => d ? { ...d, assignedAgentId: agent?.id, assignedAgentName: agent?.name } : d);
      this.conversations.update(list => list.map(c => c.id === id ? { ...c, assignedAgentId: agent?.id, assignedAgentName: agent?.name } : c));
    } catch {
      this.toast.error('Could not assign conversation.');
    }
  }

  openAgentDropdown(): void {
    if (this.agents().length === 0) this.loadAgents();
    this.showAgentDropdown.update(v => !v);
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (this.showAgentDropdown() && !(event.target as Element | null)?.closest?.('[data-agent-dropdown]')) {
      this.showAgentDropdown.set(false);
      this.agentSearch.set('');
    }
    if (this.showSnoozeMenu() && !(event.target as Element | null)?.closest?.('[data-snooze-menu]')) {
      this.showSnoozeMenu.set(false);
    }
  }

  async recordCsat(score: number): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    try {
      await this.conversationService.recordCsat(id, score);
      this.activeDetail.update(d => d ? { ...d, csatScore: score } : d);
      this.showCsatPanel.set(false);
      this.toast.success('CSAT score recorded.');
    } catch {
      this.toast.error('Could not record CSAT.');
    }
  }

  onMessageSearchInput(q: string): void {
    this.messageSearchQuery.set(q);
    if (this.messageSearchDebounce) clearTimeout(this.messageSearchDebounce);
    if (!q.trim()) { this.messageSearchResults.set([]); return; }
    this.messageSearchDebounce = setTimeout(async () => {
      this.searchingMessages.set(true);
      try {
        this.messageSearchResults.set(await this.conversationService.searchMessages(q));
      } catch { /* non-critical */ } finally {
        this.searchingMessages.set(false);
      }
    }, 350);
  }

  toggleMessageSearch(): void {
    this.showMessageSearch.update(v => !v);
    if (!this.showMessageSearch()) {
      this.messageSearchQuery.set('');
      this.messageSearchResults.set([]);
    }
  }

  async loadTemplates(): Promise<void> {
    try {
      const list = await this.conversationService.getWhatsAppTemplates();
      this.templates.set(list);
    } catch { /* non-critical */ }
  }

  onSearchInput(q: string): void {
    this.searchQuery.set(q);
    if (this.searchDebounce) clearTimeout(this.searchDebounce);
    this.searchDebounce = setTimeout(() => this.loadConversations(), 350);
  }

  slaClass(lastInboundAt?: string): string {
    if (!lastInboundAt) return '';
    const hours = (Date.now() - new Date(lastInboundAt).getTime()) / 3_600_000;
    if (hours < 1) return 'text-success';
    if (hours < 4) return 'text-warning';
    return 'text-destructive';
  }

  slaLabel(lastInboundAt?: string): string {
    if (!lastInboundAt) return '';
    const mins = Math.floor((Date.now() - new Date(lastInboundAt).getTime()) / 60_000);
    if (mins < 60) return `${mins}m`;
    const hrs = Math.floor(mins / 60);
    if (hrs < 24) return `${hrs}h`;
    return `${Math.floor(hrs / 24)}d`;
  }

  toggleBulkMode(): void {
    this.bulkMode.update(v => !v);
    if (!this.bulkMode()) this.selectedIds.set(new Set());
  }

  toggleSelect(id: string, event: Event): void {
    event.stopPropagation();
    this.selectedIds.update(set => {
      const next = new Set(set);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  readonly selectedCount = computed(() => this.selectedIds().size);

  async bulkAction(action: string): Promise<void> {
    const ids = [...this.selectedIds()];
    if (!ids.length) return;
    this.bulking.set(true);
    try {
      const updated = await this.conversationService.bulkUpdate(
        ids, action,
        action === 'Assign' ? this.currentUserId() : undefined,
        action === 'Assign' ? this.currentUserName() : undefined,
      );
      this.toast.success(`${updated} conversation(s) updated.`);
      this.selectedIds.set(new Set());
      this.bulkMode.set(false);
      await this.loadConversations();
    } catch {
      this.toast.error('Bulk action failed.');
    } finally {
      this.bulking.set(false);
    }
  }

  async openProfile(): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    this.showProfile.set(true);
    if (this.profile() && this.activeDetail()?.contactId === this.profile()?.email) return;
    this.loadingProfile.set(true);
    try {
      const p = await this.conversationService.getProfile(id);
      this.profile.set(p);
    } finally {
      this.loadingProfile.set(false);
    }
  }

  async selectConversation(id: string): Promise<void> {
    this.activeId.set(id);
    this.showSidebar.set(false);
    this.showCanned.set(false);
    this.showTemplates.set(false);
    this.showLinkModal.set(false);
    this.profile.set(null);
    this.loadingDetail.set(true);
    try {
      const detail = await this.conversationService.getById(id);
      this.activeDetail.set(detail);
      this.scrollToBottom();
      this.conversations.update(list =>
        list.map(c => c.id === id ? { ...c, unreadCount: 0 } : c),
      );
    } catch {
      this.toast.error('Could not load conversation.');
    } finally {
      this.loadingDetail.set(false);
    }
  }

  channelBgClass(ch: string): string {
    switch (ch) {
      case 'WhatsApp':  return 'bg-[#25D366]/10';
      case 'Email':     return 'bg-primary/10';
      case 'Instagram': return 'bg-[#E1306C]/10';
      default:          return 'bg-surface-hover';
    }
  }

  channelTextClass(ch: string): string {
    switch (ch) {
      case 'WhatsApp':  return 'text-[#25D366]';
      case 'Email':     return 'text-primary';
      case 'Instagram': return 'text-[#E1306C]';
      default:          return 'text-fg-muted';
    }
  }

  channelBubbleClass(ch: string): string {
    switch (ch) {
      case 'WhatsApp':  return 'bg-[#dcf8c6] text-gray-800 dark:bg-[#1a4d2e] dark:text-gray-100';
      case 'Email':     return 'bg-primary/10 text-fg';
      case 'Instagram': return 'bg-[#fce4ec] text-gray-800 dark:bg-[#4a1028] dark:text-gray-100';
      default:          return 'bg-surface-hover text-fg';
    }
  }

  statusClass(s: string): string {
    switch (s) {
      case 'Open':    return 'bg-success/10 text-success';
      case 'Pending': return 'bg-warning/10 text-warning';
      case 'Closed':  return 'bg-border text-fg-subtle';
      default:        return 'bg-surface-hover text-fg-muted';
    }
  }

  tickColorClass(deliveryStatus: string | undefined, channel: string): string {
    if (deliveryStatus === 'Read') return 'text-[#53bdeb]';
    return 'text-fg-subtle';
  }

  insertCanned(body: string): void {
    this.replyText.set(body);
    this.showCanned.set(false);
    this.cannedSearch.set('');
  }

  selectTemplate(template: WhatsAppTemplateDto): void {
    this.replyText.set(template.bodyText);
    this.showTemplates.set(false);
    this.templateSearch.set('');
  }

  async onFileSelected(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    input.value = '';

    this.uploading.set(true);
    try {
      const result = await this.conversationService.uploadAttachment(file);
      this.pendingAttachmentUrl.set(result.url);
      this.pendingAttachmentType.set(result.attachmentType);
      this.pendingAttachmentName.set(result.fileName);
    } catch {
      this.toast.error('Could not upload file.');
    } finally {
      this.uploading.set(false);
    }
  }

  clearAttachment(): void {
    this.pendingAttachmentUrl.set(null);
    this.pendingAttachmentType.set(null);
    this.pendingAttachmentName.set(null);
  }

  async assignToMe(): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    try {
      await this.conversationService.assign(id, this.currentUserId(), this.currentUserName());
      this.activeDetail.update(d => d ? { ...d, assignedAgentId: this.currentUserId(), assignedAgentName: this.currentUserName() } : d);
      this.conversations.update(list => list.map(c => c.id === id ? { ...c, assignedAgentId: this.currentUserId(), assignedAgentName: this.currentUserName() } : c));
    } catch {
      this.toast.error('Could not assign conversation.');
    }
  }

  async unassign(): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    try {
      await this.conversationService.assign(id, null, null);
      this.activeDetail.update(d => d ? { ...d, assignedAgentId: undefined, assignedAgentName: undefined } : d);
      this.conversations.update(list => list.map(c => c.id === id ? { ...c, assignedAgentId: undefined, assignedAgentName: undefined } : c));
    } catch {
      this.toast.error('Could not unassign conversation.');
    }
  }

  openLinkModal(): void {
    const d = this.activeDetail();
    this.linkContactId.set(d?.contactId ?? '');
    this.linkLeadId.set(d?.leadId ?? '');
    this.contactSearch.set('');
    this.leadSearch.set('');
    this.showContactResults.set(false);
    this.showLeadResults.set(false);
    this.showLinkModal.set(true);
    if (this.allContacts().length === 0) this.contactService.getAll().then(r => this.allContacts.set(r)).catch(() => {});
    if (this.allLeads().length === 0) this.leadService.getAll().then(r => this.allLeads.set(r)).catch(() => {});
    const contacts = this.allContacts();
    const leads = this.allLeads();
    if (d?.contactId) {
      const c = contacts.find(x => x.id === d.contactId);
      this.selectedContactName.set(c ? `${c.firstName} ${c.lastName}` : d.contactId);
      this.contactSearch.set(c ? `${c.firstName} ${c.lastName}` : d.contactId);
    } else { this.selectedContactName.set(''); }
    if (d?.leadId) {
      const l = leads.find(x => x.id === d.leadId);
      this.selectedLeadName.set(l ? `${l.firstName} ${l.lastName}` : d.leadId);
      this.leadSearch.set(l ? `${l.firstName} ${l.lastName}` : d.leadId);
    } else { this.selectedLeadName.set(''); }
  }

  selectContact(c: Contact): void {
    this.linkContactId.set(c.id);
    this.selectedContactName.set(`${c.firstName} ${c.lastName}`);
    this.contactSearch.set(`${c.firstName} ${c.lastName}`);
    this.showContactResults.set(false);
  }

  selectLead(l: Lead): void {
    this.linkLeadId.set(l.id);
    this.selectedLeadName.set(`${l.firstName} ${l.lastName}`);
    this.leadSearch.set(`${l.firstName} ${l.lastName}`);
    this.showLeadResults.set(false);
  }

  clearContact(): void {
    this.linkContactId.set('');
    this.selectedContactName.set('');
    this.contactSearch.set('');
  }

  clearLead(): void {
    this.linkLeadId.set('');
    this.selectedLeadName.set('');
    this.leadSearch.set('');
  }

  async confirmLink(): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    this.linking.set(true);
    try {
      const contactId = this.linkContactId().trim() || undefined;
      const leadId = this.linkLeadId().trim() || undefined;
      await this.conversationService.link(id, contactId, leadId);
      this.activeDetail.update(d => d ? { ...d, contactId, leadId } : d);
      this.conversations.update(list => list.map(c => c.id === id ? { ...c, contactId, leadId } : c));
      this.showLinkModal.set(false);
      this.toast.success('Conversation linked.');
    } catch {
      this.toast.error('Could not link conversation.');
    } finally {
      this.linking.set(false);
    }
  }

  toggleTemplates(): void {
    const next = !this.showTemplates();
    this.showTemplates.set(next);
    this.showCanned.set(false);
    if (next && this.templates().length === 0) {
      this.loadTemplates();
    }
  }

  async sendReply(): Promise<void> {
    const body = this.replyText().trim();
    const id = this.activeId();
    const attachmentUrl = this.pendingAttachmentUrl();
    const attachmentType = this.pendingAttachmentType();
    const noteMode = this.isNote();
    if (!body && !attachmentUrl) return;
    if (!id) return;

    this.sending.set(true);
    try {
      const msg = await this.conversationService.sendMessage(id, body, attachmentUrl ?? undefined, attachmentType ?? undefined, noteMode);
      this.replyText.set('');
      this.clearAttachment();
      this.activeDetail.update(d =>
        d ? { ...d, messages: [...d.messages, msg] } : d,
      );
      this.scrollToBottom();
      if (!noteMode) {
        this.conversations.update(list =>
          list.map(c => c.id === id ? { ...c, lastMessagePreview: body, lastMessageAt: msg.sentAt } : c),
        );
      }
    } catch {
      this.toast.error('Could not send message.');
    } finally {
      this.sending.set(false);
    }
  }

  async closeConversation(): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    this.closing.set(true);
    try {
      await this.conversationService.close(id);
      this.activeDetail.update(d => d ? { ...d, status: 'Closed' } : d);
      this.conversations.update(list =>
        list.map(c => c.id === id ? { ...c, status: 'Closed' } : c),
      );
      this.toast.success('Conversation closed.');
    } catch {
      this.toast.error('Could not close conversation.');
    } finally {
      this.closing.set(false);
    }
  }

  async reopenConversation(): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    this.reopening.set(true);
    try {
      await this.conversationService.reopen(id);
      this.activeDetail.update(d => d ? { ...d, status: 'Open' } : d);
      this.conversations.update(list => list.map(c => c.id === id ? { ...c, status: 'Open' } : c));
      this.toast.success('Conversation reopened.');
    } catch {
      this.toast.error('Could not reopen conversation.');
    } finally {
      this.reopening.set(false);
    }
  }

  async startNewConversation(): Promise<void> {
    const channel = this.newConvChannel();
    const externalId = this.newConvExternalId().trim();
    const contactName = this.newConvContactName().trim();
    const body = this.newConvBody().trim();
    if (!externalId || !contactName || !body) {
      this.toast.error('Fill in all fields before starting.'); return;
    }
    this.startingConv.set(true);
    try {
      const detail = await this.conversationService.startConversation(channel, externalId, contactName, body);
      this.conversations.update(list => [detail, ...list]);
      this.showNewConvModal.set(false);
      this.newConvExternalId.set(''); this.newConvContactName.set(''); this.newConvBody.set('');
      await this.selectConversation(detail.id);
      this.toast.success('Conversation started.');
    } catch {
      this.toast.error('Could not start conversation.');
    } finally {
      this.startingConv.set(false);
    }
  }

  async openWorkload(): Promise<void> {
    this.showWorkload.set(true);
    if (this.workloadData().length > 0) return;
    this.loadingWorkload.set(true);
    try {
      this.workloadData.set(await this.conversationService.getWorkload());
    } catch { /* non-critical */ } finally {
      this.loadingWorkload.set(false);
    }
  }

  onReplyKeydown(e: KeyboardEvent): void {
    if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) {
      this.sendReply();
    }
    if (e.key === 'Escape') {
      this.showCanned.set(false);
      this.showTemplates.set(false);
    }
  }

  onReplyInput(): void {
    const id = this.activeId();
    if (!id) return;
    this.realtime.sendTyping(id);
    if (this.typingDebounce) clearTimeout(this.typingDebounce);
    this.typingDebounce = setTimeout(() => this.realtime.sendStopTyping(id), 2000);
  }

  async mergeConversation(targetId: string): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    this.merging.set(true);
    try {
      await this.conversationService.merge(id, targetId);
      this.conversations.update(list => list.map(c => c.id === id ? { ...c, status: 'Closed' } : c));
      this.activeDetail.update(d => d ? { ...d, status: 'Closed' } : d);
      this.showMergeModal.set(false);
      this.mergeSearch.set('');
      this.toast.success('Conversations merged.');
    } catch {
      this.toast.error('Could not merge conversations.');
    } finally {
      this.merging.set(false);
    }
  }

  async snoozeConversation(minutes: number | null): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    this.snoozing.set(true);
    this.showSnoozeMenu.set(false);
    try {
      const until = minutes != null ? new Date(Date.now() + minutes * 60_000) : null;
      await this.conversationService.snooze(id, until);
      const snoozeUntil = until?.toISOString() ?? null;
      this.activeDetail.update(d => d ? { ...d, snoozeUntil } : d);
      this.conversations.update(list => list.map(c => c.id === id ? { ...c, snoozeUntil } : c));
      this.toast.success(until ? `Snoozed until ${until.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}` : 'Snooze cleared.');
    } catch {
      this.toast.error('Could not snooze conversation.');
    } finally {
      this.snoozing.set(false);
    }
  }

  openAttachmentPreview(url: string, type: string): void {
    this.attachmentPreviewUrl.set(url);
    this.attachmentPreviewType.set(type);
    this.showAttachmentModal.set(true);
  }

  closeAttachmentPreview(): void {
    this.showAttachmentModal.set(false);
    this.attachmentPreviewUrl.set(null);
    this.attachmentPreviewType.set(null);
  }

  async deleteConversation(): Promise<void> {
    const id = this.activeId();
    if (!id) return;
    this.deleting.set(true);
    try {
      await this.conversationService.deleteConversation(id);
      this.conversations.update(list => list.filter(c => c.id !== id));
      this.showDeleteConfirm.set(false);
      this.activeId.set(null);
      this.activeDetail.set(null);
      this.showSidebar.set(true);
      this.toast.success('Conversation deleted.');
    } catch {
      this.toast.error('Could not delete conversation.');
    } finally {
      this.deleting.set(false);
    }
  }

  backToList(): void {
    this.showSidebar.set(true);
    this.activeId.set(null);
    this.activeDetail.set(null);
  }
}
