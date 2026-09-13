import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { HumanizeStatusPipe } from '../../shared/pipes/humanize-status.pipe';
import { ToastService } from '../../core/toast/toast.service';
import { CandidateAuthService } from './candidate-auth.service';
import { CandidatePortalService, CandidateProfile, MyApplication } from './candidate-portal.service';

const STAGE_TONES: Record<string, BadgeTone> = {
  Applied: 'neutral',
  Screening: 'warning',
  Interview: 'warning',
  Offer: 'primary',
  Hired: 'success',
  Rejected: 'danger',
};

@Component({
  selector: 'app-career-portal',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    HumanizeStatusPipe, IconComponent, InputComponent, SkeletonComponent,
  ],
  templateUrl: './career-portal.component.html',
})
export class CareerPortalComponent implements OnInit {
  private readonly candidatePortalService = inject(CandidatePortalService);
  private readonly candidateAuth = inject(CandidateAuthService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;

  loading = signal(true);
  profile = signal<CandidateProfile | null>(null);
  applications = signal<MyApplication[]>([]);

  form = { firstName: '', lastName: '', phone: '' };
  saving = signal(false);
  uploadingResume = signal(false);

  async ngOnInit(): Promise<void> {
    const [profile, applications] = await Promise.all([
      this.candidatePortalService.getMe(),
      this.candidatePortalService.getApplications(),
    ]);
    this.profile.set(profile);
    this.form = { firstName: profile.firstName, lastName: profile.lastName, phone: profile.phone ?? '' };
    this.applications.set(applications);
    this.loading.set(false);
  }

  async saveProfile(): Promise<void> {
    if (!this.form.firstName.trim() || !this.form.lastName.trim()) return;

    this.saving.set(true);
    try {
      await this.candidatePortalService.updateMe({
        firstName: this.form.firstName.trim(),
        lastName: this.form.lastName.trim(),
        phone: this.form.phone.trim() || null,
      });
      this.profile.update((p) => (p ? { ...p, ...this.form } : p));
      this.toast.success('Your details have been updated.');
    } catch {
      this.toast.error('Could not save your details.');
    } finally {
      this.saving.set(false);
    }
  }

  async onResumeSelected(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.uploadingResume.set(true);
    try {
      await this.candidatePortalService.uploadResume(file);
      this.profile.set(await this.candidatePortalService.getMe());
      this.toast.success('Resume updated.');
    } catch {
      this.toast.error('Could not upload that resume — check it is a PDF or Word document under 10 MB.');
    } finally {
      this.uploadingResume.set(false);
      input.value = '';
    }
  }

  async downloadResume(): Promise<void> {
    const profile = this.profile();
    if (!profile?.resumeFileName) return;
    await this.candidatePortalService.downloadResume(profile.resumeFileName);
  }

  stageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
  }

  signOut(): void {
    this.candidateAuth.logout();
    this.router.navigate(['/careers', this.organisationId]);
  }
}
