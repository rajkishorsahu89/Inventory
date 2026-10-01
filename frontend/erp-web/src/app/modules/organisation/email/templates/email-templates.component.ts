import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../../shared/components/badge.component';
import { ButtonComponent } from '../../../../shared/components/button.component';
import { CardComponent } from '../../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../../shared/components/empty-state.component';
import { IconComponent } from '../../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../../shared/components/stat-card.component';
import { ToastService } from '../../../../core/toast/toast.service';
import { EmailService, EmailTemplate, SavedEmailTemplate } from '../email.service';

@Component({
  selector: 'app-email-templates',
  standalone: true,
  imports: [
    RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './email-templates.component.html',
})
export class EmailTemplatesComponent implements OnInit {
  private readonly emailService = inject(EmailService);
  private readonly toast = inject(ToastService);

  templates = signal<EmailTemplate[]>([]);
  loading = signal(true);

  savedTemplates = signal<SavedEmailTemplate[]>([]);
  loadingSaved = signal(true);
  deletingId = signal<string | null>(null);

  savedTemplateCount = computed(() => this.savedTemplates().length);

  async ngOnInit(): Promise<void> {
    await Promise.all([this.refresh(), this.refreshSaved()]);
  }

  private async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.templates.set(await this.emailService.getTemplates());
    } finally {
      this.loading.set(false);
    }
  }

  async resetToDefault(template: EmailTemplate): Promise<void> {
    await this.emailService.resetTemplate(template.code);
    await this.refresh();
    this.toast.info(`${template.label} reset to default.`);
  }

  private async refreshSaved(): Promise<void> {
    this.loadingSaved.set(true);
    try {
      this.savedTemplates.set(await this.emailService.getSavedTemplates());
    } finally {
      this.loadingSaved.set(false);
    }
  }

  async deleteSaved(template: SavedEmailTemplate): Promise<void> {
    this.deletingId.set(template.id);
    try {
      await this.emailService.deleteSavedTemplate(template.id);
      await this.refreshSaved();
      this.toast.success('Template deleted.');
    } finally {
      this.deletingId.set(null);
    }
  }
}
