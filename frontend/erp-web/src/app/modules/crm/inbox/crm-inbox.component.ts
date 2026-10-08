import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { ToastService } from '../../../core/toast/toast.service';
import { ConversationDto, ConversationDetailDto, MessageDto, ConversationService } from './conversation.service';

export type ChannelFilter = 'all' | 'WhatsApp' | 'Email' | 'Instagram';

@Component({
  selector: 'app-crm-inbox',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './crm-inbox.component.html',
})
export class CrmInboxComponent implements OnInit {
  private readonly conversationService = inject(ConversationService);
  private readonly toast = inject(ToastService);

  readonly channelFilter = signal<ChannelFilter>('all');
  readonly activeId = signal<string | null>(null);
  readonly replyText = signal('');
  readonly loading = signal(true);
  readonly sending = signal(false);
  readonly closing = signal(false);

  readonly conversations = signal<ConversationDto[]>([]);
  readonly activeDetail = signal<ConversationDetailDto | null>(null);
  readonly loadingDetail = signal(false);

  readonly filtered = computed(() => {
    const ch = this.channelFilter();
    return ch === 'all'
      ? this.conversations()
      : this.conversations().filter((c) => c.channel === ch);
  });

  readonly totalUnread = computed(() =>
    this.conversations().reduce((s, c) => s + c.unreadCount, 0),
  );

  readonly channelTabs: { value: ChannelFilter; label: string }[] = [
    { value: 'all', label: 'All' },
    { value: 'WhatsApp', label: 'WhatsApp' },
    { value: 'Email', label: 'Email' },
    { value: 'Instagram', label: 'Instagram' },
  ];

  async ngOnInit(): Promise<void> {
    await this.loadConversations();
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

  async selectConversation(id: string): Promise<void> {
    this.activeId.set(id);
    this.loadingDetail.set(true);
    try {
      const detail = await this.conversationService.getById(id);
      this.activeDetail.set(detail);
      this.conversations.update((list) =>
        list.map((c) => (c.id === id ? { ...c, unreadCount: 0 } : c)),
      );
    } catch {
      this.toast.error('Could not load conversation.');
    } finally {
      this.loadingDetail.set(false);
    }
  }

  channelOf(c: ConversationDto | ConversationDetailDto): string {
    return c.channel;
  }

  channelLabel(ch: string): string {
    return ch;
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

  async sendReply(): Promise<void> {
    const body = this.replyText().trim();
    const id = this.activeId();
    if (!body || !id) return;

    this.sending.set(true);
    try {
      const msg = await this.conversationService.sendMessage(id, body);
      this.replyText.set('');
      this.activeDetail.update((d) =>
        d ? { ...d, messages: [...d.messages, msg] } : d,
      );
      this.conversations.update((list) =>
        list.map((c) => (c.id === id ? { ...c, lastMessagePreview: body, lastMessageAt: msg.sentAt } : c)),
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
      this.activeDetail.update((d) => d ? { ...d, status: 'Closed' } : d);
      this.conversations.update((list) =>
        list.map((c) => (c.id === id ? { ...c, status: 'Closed' } : c)),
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
  }
}
