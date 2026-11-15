import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { ConversationService, WhatsAppTemplateDto } from './conversation.service';

const CATEGORY_OPTIONS = ['MARKETING', 'UTILITY', 'AUTHENTICATION'];
const LANGUAGE_OPTIONS = ['en', 'en_US', 'hi', 'mr', 'gu', 'ta', 'te', 'kn', 'bn', 'pa'];

@Component({
  selector: 'app-whatsapp-templates',
  standalone: true,
  imports: [
    FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    ModalComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './whatsapp-templates.component.html',
})
export class WhatsAppTemplatesComponent implements OnInit {
  private readonly conversationService = inject(ConversationService);
  private readonly toast = inject(ToastService);

  readonly categoryOptions = CATEGORY_OPTIONS;
  readonly languageOptions = LANGUAGE_OPTIONS;

  loading = signal(true);
  templates = signal<WhatsAppTemplateDto[]>([]);
  showAddModal = signal(false);
  editingTemplate = signal<WhatsAppTemplateDto | null>(null);
  saving = signal(false);
  syncing = signal(false);
  deletingId = signal<string | null>(null);
  confirmDelete = signal<WhatsAppTemplateDto | null>(null);
  error = signal('');

  form = { name: '', language: 'en', category: 'MARKETING', bodyText: '', isActive: true };

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.templates.set(await this.conversationService.getWhatsAppTemplates());
    } catch {
      this.toast.error('Could not load templates.');
    } finally {
      this.loading.set(false);
    }
  }

  openAddModal(): void {
    this.editingTemplate.set(null);
    this.form = { name: '', language: 'en', category: 'MARKETING', bodyText: '', isActive: true };
    this.error.set('');
    this.showAddModal.set(true);
  }

  openEditModal(template: WhatsAppTemplateDto): void {
    this.editingTemplate.set(template);
    this.form = { name: template.name, language: template.language, category: template.category, bodyText: template.bodyText, isActive: template.isActive };
    this.error.set('');
    this.showAddModal.set(true);
  }

  isValid(): boolean {
    return !!(this.form.name.trim() && this.form.bodyText.trim());
  }

  async save(): Promise<void> {
    if (!this.isValid()) return;
    this.saving.set(true);
    this.error.set('');
    const editing = this.editingTemplate();
    try {
      if (editing) {
        await this.conversationService.updateWhatsAppTemplate(editing.id, {
          name: this.form.name.trim(),
          language: this.form.language,
          category: this.form.category,
          bodyText: this.form.bodyText.trim(),
          isActive: this.form.isActive,
        });
        this.toast.success('Template updated.');
      } else {
        await this.conversationService.createWhatsAppTemplate({
          name: this.form.name.trim(),
          language: this.form.language,
          category: this.form.category,
          bodyText: this.form.bodyText.trim(),
        });
        this.toast.success('Template created.');
      }
      this.showAddModal.set(false);
      await this.load();
    } catch {
      this.error.set('Could not save template — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  async confirmAndDelete(): Promise<void> {
    const template = this.confirmDelete();
    if (!template) return;
    this.confirmDelete.set(null);
    this.deletingId.set(template.id);
    try {
      await this.conversationService.deleteWhatsAppTemplate(template.id);
      this.templates.update((list) => list.filter((t) => t.id !== template.id));
      this.toast.success(`"${template.name}" deleted.`);
    } catch {
      this.toast.error('Could not delete this template.');
    } finally {
      this.deletingId.set(null);
    }
  }

  async sync(): Promise<void> {
    this.syncing.set(true);
    try {
      const result = await this.conversationService.syncWhatsAppTemplates();
      this.toast.success(`Synced: ${result.added} new, ${result.updated} updated (${result.total} total APPROVED).`);
      await this.load();
    } catch (err: any) {
      const msg = err?.error?.message ?? err?.message ?? 'Could not sync templates.';
      this.toast.error(msg);
    } finally {
      this.syncing.set(false);
    }
  }

  lastSyncedAt(): string | null {
    const dates = this.templates()
      .map(t => t.lastSyncedAt)
      .filter((d): d is string => !!d);
    if (dates.length === 0) return null;
    return dates.sort().reverse()[0];
  }

  formatSyncAgo(iso: string): string {
    const diff = Date.now() - new Date(iso).getTime();
    const mins = Math.floor(diff / 60000);
    if (mins < 1) return 'just now';
    if (mins < 60) return `${mins} min ago`;
    const hrs = Math.floor(mins / 60);
    if (hrs < 24) return `${hrs} hr ago`;
    return `${Math.floor(hrs / 24)} days ago`;
  }

  categoryTone(category: string): 'primary' | 'success' | 'warning' | 'neutral' {
    switch (category) {
      case 'MARKETING': return 'primary';
      case 'UTILITY': return 'success';
      case 'AUTHENTICATION': return 'warning';
      default: return 'neutral';
    }
  }
}
