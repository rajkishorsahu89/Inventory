import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../../shared/components/button.component';
import { CardComponent } from '../../../../shared/components/card.component';
import { InputComponent } from '../../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../../shared/components/skeleton.component';
import { TextareaComponent } from '../../../../shared/components/textarea.component';
import { ToastService } from '../../../../core/toast/toast.service';
import { EmailService } from '../email.service';

@Component({
  selector: 'app-saved-email-template-form',
  standalone: true,
  imports: [FormsModule, RouterLink, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SkeletonComponent, TextareaComponent],
  templateUrl: './saved-email-template-form.component.html',
})
export class SavedEmailTemplateFormComponent implements OnInit {
  private readonly emailService = inject(EmailService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  private readonly id = this.route.snapshot.paramMap.get('id');
  readonly isNew = this.id === null;

  loading = signal(!this.isNew);
  saving = signal(false);
  form = { name: '', subject: '', body: '' };

  private loaded = { name: '', subject: '', body: '' };

  async ngOnInit(): Promise<void> {
    if (this.isNew) return;

    this.loading.set(true);
    try {
      const templates = await this.emailService.getSavedTemplates();
      const found = templates.find((t) => t.id === this.id);
      if (found) {
        this.form = { name: found.name, subject: found.subject, body: found.body };
        this.loaded = { ...this.form };
      }
    } finally {
      this.loading.set(false);
    }
  }

  isDirty(): boolean {
    return this.isNew || this.loaded.name !== this.form.name || this.loaded.subject !== this.form.subject || this.loaded.body !== this.form.body;
  }

  get isValid(): boolean {
    return !!this.form.name.trim() && !!this.form.subject.trim() && !!this.form.body.trim();
  }

  async save(): Promise<void> {
    if (!this.isValid) return;

    this.saving.set(true);
    try {
      if (this.isNew) {
        await this.emailService.createSavedTemplate(this.form.name.trim(), 'General', this.form.subject.trim(), this.form.body);
      } else {
        await this.emailService.updateSavedTemplate(this.id!, this.form.name.trim(), 'General', this.form.subject.trim(), this.form.body);
      }
      this.toast.success('Template saved.');
      this.router.navigate(['/organisation/email/templates']);
    } catch {
      this.toast.error('Could not save this template.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/organisation/email/templates']);
  }
}
