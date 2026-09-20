import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonComponent } from '../../../../shared/components/button.component';
import { CardComponent } from '../../../../shared/components/card.component';
import { InputComponent } from '../../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../../shared/components/skeleton.component';
import { TextareaComponent } from '../../../../shared/components/textarea.component';
import { ToastService } from '../../../../core/toast/toast.service';
import { EmailService, EmailTemplate } from '../email.service';

@Component({
  selector: 'app-email-template-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SkeletonComponent, TextareaComponent],
  templateUrl: './email-template-form.component.html',
})
export class EmailTemplateFormComponent implements OnInit {
  private readonly emailService = inject(EmailService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  private readonly code = this.route.snapshot.paramMap.get('code')!;

  loading = signal(true);
  saving = signal(false);
  template = signal<EmailTemplate | null>(null);
  form = { subject: '', body: '' };

  // Badge only shows once the loaded content and the form actually diverge —
  // opening the page to look at an existing template isn't "unsaved". A plain
  // method (not computed()) because `form` is a plain mutable object bound via
  // ngModel, not a signal — computed() wouldn't see those mutations.
  isDirty(): boolean {
    const original = this.template();
    return !!original && (original.subject !== this.form.subject || original.body !== this.form.body);
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const templates = await this.emailService.getTemplates();
      const found = templates.find((t) => t.code === this.code) ?? null;
      this.template.set(found);
      if (found) this.form = { subject: found.subject, body: found.body };
    } finally {
      this.loading.set(false);
    }
  }

  async save(): Promise<void> {
    if (!this.form.subject.trim() || !this.form.body.trim()) return;

    this.saving.set(true);
    try {
      await this.emailService.saveTemplate(this.code, this.form.subject, this.form.body);
      this.toast.success('Template saved.');
      this.router.navigate(['/organisation/email/templates']);
    } catch {
      this.toast.error('Could not save this template.');
    } finally {
      this.saving.set(false);
    }
  }

  async resetToDefault(): Promise<void> {
    await this.emailService.resetTemplate(this.code);
    this.toast.info('Reset to default.');
    this.router.navigate(['/organisation/email/templates']);
  }

  cancel(): void {
    this.router.navigate(['/organisation/email/templates']);
  }
}
