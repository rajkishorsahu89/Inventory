import { DatePipe } from '@angular/common';
import { Component, OnInit, OnDestroy, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { ToastService } from '../../../core/toast/toast.service';
import { AuthService } from '../../../core/auth/auth.service';
import { ConversationDto, ConversationDetailDto, ConversationService } from './conversation.service';
import { InboxRealtimeService } from './inbox-realtime.service';
import { CannedResponsesService, CannedResponseDto } from './canned-responses.service';

export type ChannelFilter = 'all' | 'WhatsApp' | 'Email' | 'Instagram';
export type AssignFilter = 'all' | 'mine';

@Component({
  selector: 'app-crm-inbox',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './crm-inbox.component.html',
})
export class CrmInboxComponent implements OnInit, OnDestroy {
  private readonly conversationService = inject(ConversationService);
  private readonly cannedResponsesService = inject(CannedResponsesService);
  private readonly realtime = inject(InboxRealtimeService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);

  readonly channelFilter = signal<ChannelFilter>('all');
  readonly assignFilter = signal<AssignFilter>('all');
  readonly activeId = signal<string | null>(null);
  readonly replyText = signal('');
  readonly loading = signal(true);
  readonly sending = signal(false);
  readonly closing = signal(false);
  readonly showCanned = signal(false);
  readonly cannedSearch = signal('');

  readonly conversations = signal<ConversationDto[]>([]);
  readonly activeDetail = signal<ConversationDetailDto | null>(null);
  readonly loadingDetail = signal(false);
  readonly cannedResponses = signal<CannedResponseDto[]>([]);

  readonly currentUserId = computed(() => this.auth.userId() ?? '');
  readonly currentUserName = computed(() => {
    const c = this.auth.claims();
    return c ? ((c['given_name'] as string ?? '') + ' ' + (c['family_name'] as string ?? '')).trim() || 'Me' : 'Me';
  });

  readonly filtered = computed(() => {
    let list = this.conversations();
    const ch = this.channelFilter();
    const af = this.assignFilter();
    if (ch !== 'all') list = list.filter(c => c.channel === ch);
    if (af === 'mine') list = list.filter(c => c.assignedAgentId === this.currentUserId());
    return list;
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

  readonly channelTabs: { value: ChannelFilter; label: string }[] = [
    { value: 'all', label: 'All' },
    { value: 'WhatsApp', label: 'WhatsApp' },
    { value: 'Email', label: 'Email' },
    { value: 'Instagram', label: 'Instagram' },
  ];

  private readonly newMessageHandler = (detail: ConversationDetailDto) => {
    // Update or prepend the conversation in the list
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

    // If this conversation is open, append the message live
    if (this.activeId() === detail.id) {
      this.activeDetail.set(detail);
    }
  };

  async ngOnInit(): Promise<void> {
    const token = this.auth.token();
    if (token) this.realtime.connect(token);
    this.realtime.onNewMessage(this.newMessageHandler);

    await Promise.all([this.loadConversations(), this.loadCannedResponses()]);
  }

  ngOnDestroy(): void {
    this.realtime.offNewMessage(this.newMessageHandler);
  }

  async loadConversations(): Promise<void> {
    this.loading.set(true);
    try {
      const list = await this.conversationService.getAll();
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

  async selectConversation(id: string): Promise<void> {
    this.activeId.set(id);
    this.showCanned.set(false);
    this.loadingDetail.set(true);
    try {
      const detail = await this.conversationService.getById(id);
      this.activeDetail.set(detail);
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

  insertCanned(body: string): void {
    this.replyText.set(body);
    this.showCanned.set(false);
    this.cannedSearch.set('');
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

  async sendReply(): Promise<void> {
    const body = this.replyText().trim();
    const id = this.activeId();
    if (!body || !id) return;

    this.sending.set(true);
    try {
      const msg = await this.conversationService.sendMessage(id, body);
      this.replyText.set('');
      this.activeDetail.update(d =>
        d ? { ...d, messages: [...d.messages, msg] } : d,
      );
      this.conversations.update(list =>
        list.map(c => c.id === id ? { ...c, lastMessagePreview: body, lastMessageAt: msg.sentAt } : c),
      );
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

  onReplyKeydown(e: KeyboardEvent): void {
    if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) {
      this.sendReply();
    }
    if (e.key === 'Escape') {
      this.showCanned.set(false);
    }
  }
}
