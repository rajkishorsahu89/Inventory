import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../../../shared/components/badge.component';
import { ButtonComponent } from '../../../../shared/components/button.component';
import { CardComponent } from '../../../../shared/components/card.component';
import { InputComponent } from '../../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../../shared/components/skeleton.component';
import { ToastService } from '../../../../core/toast/toast.service';
import { EmailService, EmailTemplate } from '../email.service';

@Component({
  selector: 'app-email-templates',
  standalone: true,
  imports: [FormsModule, BadgeComponent, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './email-templates.component.html',
})
export class EmailTemplatesComponent implements OnInit {
  private readonly emailService = inject(EmailService);
  private readonly toast = inject(ToastService);

  templates = signal<EmailTemplate[]>([]);
  loading = signal(true);
  editingCode = signal<string | null>(null);
  editForm = { subject: '', body: '' };
  saving = signal(false);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.templates.set(await this.emailService.getTemplates());
    } finally {
      this.loading.set(false);
    }
  }

  startEdit(template: EmailTemplate): void {
    this.editingCode.set(template.code);
    this.editForm = { subject: template.subject, body: template.body };
  }

  cancelEdit(): void {
    this.editingCode.set(null);
  }

  async save(template: EmailTemplate): Promise<void> {
    this.saving.set(true);
    try {
      await this.emailService.saveTemplate(template.code, this.editForm.subject, this.editForm.body);
      this.editingCode.set(null);
      await this.refresh();
      this.toast.success('Template saved.');
    } catch {
      this.toast.error('Could not save this template.');
    } finally {
      this.saving.set(false);
    }
  }

  async resetToDefault(template: EmailTemplate): Promise<void> {
    await this.emailService.resetTemplate(template.code);
    await this.refresh();
    this.toast.info(`${template.label} reset to default.`);
  }
}
