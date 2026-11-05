import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BrandLogoComponent } from '../../shared/components/brand-logo.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { HumanizeStatusPipe } from '../../shared/pipes/humanize-status.pipe';
import { CareersService, PublicJobPostingDetail } from './careers.service';

@Component({
  selector: 'app-career-apply',
  standalone: true,
  imports: [
    FormsModule, RouterLink, BrandLogoComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, HumanizeStatusPipe, IconComponent, InputComponent, SkeletonComponent,
  ],
  templateUrl: './career-apply.component.html',
})
export class CareerApplyComponent implements OnInit {
  private readonly careersService = inject(CareersService);
  private readonly route = inject(ActivatedRoute);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;
  readonly jobPostingId = this.route.snapshot.paramMap.get('postingId')!;

  readonly currentYear = new Date().getFullYear();

  loading = signal(true);
  notFound = signal(false);
  organisationName = signal('');
  logoUrl = signal<string | null>(null);
  posting = signal<PublicJobPostingDetail | null>(null);

  form = { firstName: '', lastName: '', email: '', phone: '' };
  resumeFile = signal<File | null>(null);
  submitting = signal(false);
  submitted = signal(false);
  error = signal('');

  async ngOnInit(): Promise<void> {
    try {
      const [{ organisationName, logoUrl, posting }, careersPage] = await Promise.all([
        this.careersService.getPosting(this.organisationId, this.jobPostingId),
        this.careersService.getCareersPage(this.organisationId).catch(() => null),
      ]);
      this.organisationName.set(organisationName);
      this.logoUrl.set(logoUrl ?? careersPage?.logoUrl ?? null);
      this.posting.set(posting);
    } catch {
      this.notFound.set(true);
    } finally {
      this.loading.set(false);
    }
  }

  onResumeSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.resumeFile.set(input.files?.[0] ?? null);
  }

  async submit(): Promise<void> {
    const resume = this.resumeFile();
    if (!this.form.firstName.trim() || !this.form.lastName.trim() || !this.form.email.trim() || !resume) return;

    this.submitting.set(true);
    this.error.set('');
    try {
      await this.careersService.apply(this.organisationId, this.jobPostingId, {
        firstName: this.form.firstName.trim(),
        lastName: this.form.lastName.trim(),
        email: this.form.email.trim(),
        phone: this.form.phone.trim(),
        resume,
      });
      this.submitted.set(true);
    } catch (err) {
      if (err instanceof HttpErrorResponse && err.status === 409) {
        this.error.set("You've already applied to this position with this email address.");
      } else if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
        this.error.set(err.error.error);
      } else {
        this.error.set('Could not submit your application. Please try again.');
      }
    } finally {
      this.submitting.set(false);
    }
  }
}
