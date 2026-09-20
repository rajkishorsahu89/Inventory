import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../../shared/components/badge.component';
import { ButtonComponent } from '../../../../shared/components/button.component';
import { CardComponent } from '../../../../shared/components/card.component';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../../shared/components/skeleton.component';
import { ToastService } from '../../../../core/toast/toast.service';
import { EmailService, EmailTemplate } from '../email.service';

@Component({
  selector: 'app-email-templates',
  standalone: true,
  imports: [RouterLink, BadgeComponent, ButtonComponent, CardComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './email-templates.component.html',
})
export class EmailTemplatesComponent implements OnInit {
  private readonly emailService = inject(EmailService);
  private readonly toast = inject(ToastService);

  templates = signal<EmailTemplate[]>([]);
  loading = signal(true);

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

  async resetToDefault(template: EmailTemplate): Promise<void> {
    await this.emailService.resetTemplate(template.code);
    await this.refresh();
    this.toast.info(`${template.label} reset to default.`);
  }
}
