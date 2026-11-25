import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { MarketingService, WaTemplate } from './marketing.service';

const CATEGORY_OPTIONS = ['MARKETING', 'UTILITY', 'AUTHENTICATION'];
const LANGUAGE_OPTIONS = ['en', 'en_US', 'hi', 'mr', 'gu', 'ta', 'te', 'kn', 'bn', 'pa'];

const CATEGORY_TONES: Record<string, BadgeTone> = {
  MARKETING: 'primary',
  UTILITY: 'neutral',
  AUTHENTICATION: 'warning',
};

interface ChannelTab {
  id: string;
  label: string;
  icon: string;
  canSync: boolean;
  emptyTitle: string;
  emptyDesc: string;
}

const CHANNEL_TABS: ChannelTab[] = [
  {
    id: 'WhatsApp',
    label: 'WhatsApp',
    icon: '💬',
    canSync: true,
    emptyTitle: 'No WhatsApp templates yet',
    emptyDesc: 'Create a template manually or sync approved templates from your Meta Business Manager account.',
  },
  {
    id: 'FacebookMessenger',
    label: 'Messenger',
    icon: '📘',
    canSync: true,
    emptyTitle: 'No Messenger templates yet',
    emptyDesc: 'Create message templates for your Facebook Messenger automations, or sync quick-reply templates from your Meta Page.',
  },
  {
    id: 'Instagram',
    label: 'Instagram',
    icon: '📸',
    canSync: true,
    emptyTitle: 'No Instagram templates yet',
    emptyDesc: 'Create message templates for your Instagram DM automations, or sync quick-reply templates from your Meta Page.',
  },
];

@Component({
  selector: 'app-marketing-templates',
  standalone: true,
  imports: [
    FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    ModalComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './marketing-templates.component.html',
})
export class MarketingTemplatesComponent implements OnInit {
  private readonly service = inject(MarketingService);
  private readonly toast = inject(ToastService);

  readonly categoryOptions = CATEGORY_OPTIONS;
  readonly languageOptions = LANGUAGE_OPTIONS;
  readonly channelTabs = CHANNEL_TABS;

  activeChannel = signal<string>('WhatsApp');
  loading = signal(true);
  templates = signal<WaTemplate[]>([]);
  showAddModal = signal(false);
  editingTemplate = signal<WaTemplate | null>(null);
  saving = signal(false);
  syncing = signal(false);
  deletingId = signal<string | null>(null);
  confirmDelete = signal<WaTemplate | null>(null);
  error = signal('');

  form = { name: '', language: 'en', category: 'MARKETING', bodyText: '', isActive: true };

  readonly activeTab = computed(() => CHANNEL_TABS.find(t => t.id === this.activeChannel()) ?? CHANNEL_TABS[0]);

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async selectChannel(channel: string): Promise<void> {
    this.activeChannel.set(channel);
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.templates.set(await this.service.getTemplates(this.activeChannel()));
    } catch {
      this.toast.error('Could not load templates.');
    } finally {
      this.loading.set(false);
    }
  }

  openAdd(): void {
    this.editingTemplate.set(null);
    this.form = { name: '', language: 'en', category: 'MARKETING', bodyText: '', isActive: true };
    this.error.set('');
    this.showAddModal.set(true);
  }

  openEdit(t: WaTemplate): void {
    this.editingTemplate.set(t);
    this.form = { name: t.name, language: t.language, category: t.category, bodyText: t.bodyText, isActive: t.isActive };
    this.error.set('');
    this.showAddModal.set(true);
  }

  async save(): Promise<void> {
    if (!this.form.name.trim() || !this.form.bodyText.trim()) {
      this.error.set('Name and body are required.');
      return;
    }
    this.saving.set(true);
    this.error.set('');
    try {
      const editing = this.editingTemplate();
      if (editing) {
        await this.service.updateTemplate(editing.id, { channel: editing.channel, ...this.form });
        this.toast.success('Template updated.');
      } else {
        await this.service.createTemplate({ channel: this.activeChannel(), ...this.form });
        this.toast.success('Template saved.');
      }
      this.showAddModal.set(false);
      await this.load();
    } catch {
      this.error.set('Could not save this template. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  async syncFromMeta(): Promise<void> {
    this.syncing.set(true);
    try {
      const result = await this.service.syncTemplates(this.activeChannel());
      this.toast.success(`Sync complete — ${result.added} added, ${result.updated} updated (${result.total} total).`);
      await this.load();
    } catch (err: any) {
      const msg = err?.error?.error ?? err?.error?.detail ?? err?.error?.message ?? null;
      this.toast.error(msg ?? 'Sync failed. Check your Meta connection in CRM settings.');
    } finally {
      this.syncing.set(false);
    }
  }

  async deleteTemplate(t: WaTemplate): Promise<void> {
    this.deletingId.set(t.id);
    try {
      await this.service.deleteTemplate(t.id);
      this.toast.success('Template deleted.');
      this.confirmDelete.set(null);
      await this.load();
    } catch {
      this.toast.error('Could not delete this template.');
    } finally {
      this.deletingId.set(null);
    }
  }

  categoryTone(cat: string): BadgeTone {
    return CATEGORY_TONES[cat] ?? 'neutral';
  }

  variableCount(text: string): number {
    return (text.match(/\{\{[0-9]+\}\}/g) ?? []).length;
  }
}
