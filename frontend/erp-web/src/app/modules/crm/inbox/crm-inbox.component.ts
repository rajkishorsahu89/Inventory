import { DatePipe } from '@angular/common';
import { Component, computed, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';

export type Channel = 'whatsapp' | 'email' | 'instagram';
export type ConversationStatus = 'open' | 'pending' | 'closed';

export interface Message {
  id: string;
  body: string;
  direction: 'inbound' | 'outbound';
  sentAt: Date;
  senderName: string;
}

export interface Conversation {
  id: string;
  channel: Channel;
  contactName: string;
  contactCompany: string;
  contactId: string;
  status: ConversationStatus;
  lastMessageAt: Date;
  unreadCount: number;
  messages: Message[];
}

const now = new Date();
const ago = (minutes: number) => new Date(now.getTime() - minutes * 60_000);

const MOCK: Conversation[] = [
  {
    id: 'c1',
    channel: 'whatsapp',
    contactName: 'Priya Sharma',
    contactCompany: 'Infosys Ltd.',
    contactId: 'lead-1',
    status: 'open',
    lastMessageAt: ago(3),
    unreadCount: 2,
    messages: [
      { id: 'm1', direction: 'inbound',  body: 'Hi, I saw your product demo last week. Really impressed!', sentAt: ago(65), senderName: 'Priya Sharma' },
      { id: 'm2', direction: 'outbound', body: 'Thanks Priya! Happy to answer any questions. What feature caught your eye?', sentAt: ago(60), senderName: 'You' },
      { id: 'm3', direction: 'inbound',  body: 'The automated payroll calculations look great. Can we schedule a call?', sentAt: ago(10), senderName: 'Priya Sharma' },
      { id: 'm4', direction: 'inbound',  body: 'Tomorrow afternoon works for me if you\'re free?', sentAt: ago(3), senderName: 'Priya Sharma' },
    ],
  },
  {
    id: 'c2',
    channel: 'email',
    contactName: 'Rahul Mehta',
    contactCompany: 'TCS Global',
    contactId: 'opp-1',
    status: 'pending',
    lastMessageAt: ago(45),
    unreadCount: 1,
    messages: [
      { id: 'm1', direction: 'outbound', body: 'Hi Rahul, following up on the enterprise proposal we sent over. Let me know if you have any questions.', sentAt: ago(300), senderName: 'You' },
      { id: 'm2', direction: 'inbound',  body: 'Thanks for the follow-up. I\'ve shared it with our procurement team. Expect a response by end of week.', sentAt: ago(45), senderName: 'Rahul Mehta' },
    ],
  },
  {
    id: 'c3',
    channel: 'instagram',
    contactName: 'Ananya Iyer',
    contactCompany: 'Startup Hub',
    contactId: 'lead-3',
    status: 'open',
    lastMessageAt: ago(90),
    unreadCount: 0,
    messages: [
      { id: 'm1', direction: 'inbound',  body: 'Hey! Saw your post about the HR module. Do you support small teams (under 50 people)?', sentAt: ago(180), senderName: 'Ananya Iyer' },
      { id: 'm2', direction: 'outbound', body: 'Absolutely! Our Starter plan is built for teams from 10–100. Would you like a quick walkthrough?', sentAt: ago(150), senderName: 'You' },
      { id: 'm3', direction: 'inbound',  body: 'Yes please! What\'s the pricing like?', sentAt: ago(90), senderName: 'Ananya Iyer' },
    ],
  },
  {
    id: 'c4',
    channel: 'whatsapp',
    contactName: 'Vikram Nair',
    contactCompany: 'Wipro Technologies',
    contactId: 'lead-4',
    status: 'closed',
    lastMessageAt: ago(500),
    unreadCount: 0,
    messages: [
      { id: 'm1', direction: 'inbound',  body: 'Received the invoice. Payment processed.', sentAt: ago(500), senderName: 'Vikram Nair' },
      { id: 'm2', direction: 'outbound', body: 'Great, thank you Vikram! Welcome aboard. Your onboarding specialist will reach out shortly.', sentAt: ago(495), senderName: 'You' },
    ],
  },
  {
    id: 'c5',
    channel: 'email',
    contactName: 'Deepa Krishnan',
    contactCompany: 'HCL Technologies',
    contactId: 'opp-2',
    status: 'open',
    lastMessageAt: ago(720),
    unreadCount: 0,
    messages: [
      { id: 'm1', direction: 'inbound',  body: 'We need a compliance module that handles PF, ESI and PT. Does your payroll support all three?', sentAt: ago(800), senderName: 'Deepa Krishnan' },
      { id: 'm2', direction: 'outbound', body: 'Yes, Deepa — full PF, ESI and state-wise PT is included out of the box. I can send a compliance checklist if helpful.', sentAt: ago(720), senderName: 'You' },
    ],
  },
  {
    id: 'c6',
    channel: 'instagram',
    contactName: 'Arjun Kapoor',
    contactCompany: 'EdgeTech Solutions',
    contactId: 'lead-6',
    status: 'pending',
    lastMessageAt: ago(1200),
    unreadCount: 3,
    messages: [
      { id: 'm1', direction: 'inbound',  body: 'Love the UI! Is there a free trial?', sentAt: ago(1400), senderName: 'Arjun Kapoor' },
      { id: 'm2', direction: 'outbound', body: 'Thanks Arjun! Yes — 14 days free, no credit card required. I can send you the link.', sentAt: ago(1300), senderName: 'You' },
      { id: 'm3', direction: 'inbound',  body: 'That would be great!', sentAt: ago(1220), senderName: 'Arjun Kapoor' },
      { id: 'm4', direction: 'inbound',  body: 'Also does it support multi-currency?', sentAt: ago(1210), senderName: 'Arjun Kapoor' },
      { id: 'm5', direction: 'inbound',  body: 'And what about API integrations?', sentAt: ago(1200), senderName: 'Arjun Kapoor' },
    ],
  },
];

@Component({
  selector: 'app-crm-inbox',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, ButtonComponent, IconComponent, PageHeaderComponent],
  templateUrl: './crm-inbox.component.html',
})
export class CrmInboxComponent {
  readonly channelFilter = signal<Channel | 'all'>('all');
  readonly activeId = signal<string>(MOCK[0].id);
  readonly replyText = signal('');
  readonly sending = signal(false);

  readonly conversations = signal<Conversation[]>(MOCK);

  readonly filtered = computed(() => {
    const ch = this.channelFilter();
    return ch === 'all'
      ? this.conversations()
      : this.conversations().filter((c) => c.channel === ch);
  });

  readonly active = computed(() =>
    this.conversations().find((c) => c.id === this.activeId()) ?? this.conversations()[0],
  );

  readonly totalUnread = computed(() =>
    this.conversations().reduce((s, c) => s + c.unreadCount, 0),
  );

  readonly channelTabs: { value: Channel | 'all'; label: string }[] = [
    { value: 'all', label: 'All' },
    { value: 'whatsapp', label: 'WhatsApp' },
    { value: 'email', label: 'Email' },
    { value: 'instagram', label: 'Instagram' },
  ];

  selectConversation(id: string): void {
    this.activeId.set(id);
    this.conversations.update((list) =>
      list.map((c) => (c.id === id ? { ...c, unreadCount: 0 } : c)),
    );
  }

  channelLabel(ch: Channel): string {
    return ch === 'whatsapp' ? 'WhatsApp' : ch === 'email' ? 'Email' : 'Instagram';
  }

  channelBgClass(ch: Channel): string {
    switch (ch) {
      case 'whatsapp':  return 'bg-[#25D366]/10';
      case 'email':     return 'bg-primary/10';
      case 'instagram': return 'bg-[#E1306C]/10';
    }
  }

  channelTextClass(ch: Channel): string {
    switch (ch) {
      case 'whatsapp':  return 'text-[#25D366]';
      case 'email':     return 'text-primary';
      case 'instagram': return 'text-[#E1306C]';
    }
  }

  channelBubbleClass(ch: Channel): string {
    switch (ch) {
      case 'whatsapp':  return 'bg-[#dcf8c6] text-gray-800 dark:bg-[#1a4d2e] dark:text-gray-100';
      case 'email':     return 'bg-primary/10 text-fg';
      case 'instagram': return 'bg-[#fce4ec] text-gray-800 dark:bg-[#4a1028] dark:text-gray-100';
    }
  }

  statusClass(s: ConversationStatus): string {
    switch (s) {
      case 'open':    return 'bg-success/10 text-success';
      case 'pending': return 'bg-warning/10 text-warning';
      case 'closed':  return 'bg-border text-fg-subtle';
    }
  }

  sendReply(): void {
    const body = this.replyText().trim();
    if (!body) return;
    this.sending.set(true);
    setTimeout(() => {
      const msg: Message = {
        id: `m-${Date.now()}`,
        direction: 'outbound',
        body,
        sentAt: new Date(),
        senderName: 'You',
      };
      this.conversations.update((list) =>
        list.map((c) =>
          c.id === this.activeId()
            ? { ...c, messages: [...c.messages, msg], lastMessageAt: new Date() }
            : c,
        ),
      );
      this.replyText.set('');
      this.sending.set(false);
    }, 400);
  }

  onReplyKeydown(e: KeyboardEvent): void {
    if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) {
      this.sendReply();
    }
  }
}
