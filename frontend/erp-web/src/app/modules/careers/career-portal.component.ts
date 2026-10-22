import { CurrencyPipe, DatePipe } from '@angular/common';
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
import { CandidatePortalService, CandidateProfile, MyApplication, MyOffer } from './candidate-portal.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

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
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    HumanizeStatusPipe, IconComponent, InputComponent, SkeletonComponent,
    OrgCurrencyPipe],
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

  offersByApplication = signal<Record<string, MyOffer | null>>({});
  decliningApplicationId = signal<string | null>(null);
  respondingId = signal<string | null>(null);
  declineReasonDraft: Record<string, string> = {};

  async ngOnInit(): Promise<void> {
    const [profile, applications] = await Promise.all([
      this.candidatePortalService.getMe(),
      this.candidatePortalService.getApplications(),
    ]);
    this.profile.set(profile);
    this.form = { firstName: profile.firstName, lastName: profile.lastName, phone: profile.phone ?? '' };
    this.applications.set(applications);
    this.loading.set(false);
    await this.loadOffers();
  }

  // Only applications sitting at (or past) the Offer stage can have one — same
  // narrowing as the admin pipeline view, to avoid a guaranteed-404 request per
  // application that never had an offer.
  private async loadOffers(): Promise<void> {
    const candidates = this.applications().filter((a) => a.stage === 'Offer' || a.stage === 'Hired' || a.stage === 'Rejected');
    const results = await Promise.all(candidates.map((a) => this.candidatePortalService.getOffer(a.id)));
    this.offersByApplication.update((map) => {
      const next = { ...map };
      candidates.forEach((a, i) => (next[a.id] = results[i]));
      return next;
    });
  }

  offerFor(application: MyApplication): MyOffer | null {
    return this.offersByApplication()[application.id] ?? null;
  }

  offerStatusTone(status: string): BadgeTone {
    if (status === 'Accepted') return 'success';
    if (status === 'Declined') return 'danger';
    return 'warning';
  }

  async acceptOffer(application: MyApplication): Promise<void> {
    this.respondingId.set(application.id);
    try {
      await this.candidatePortalService.acceptOffer(application.id);
      await this.loadOffers();
      this.toast.success('Offer accepted — congratulations!');
    } catch {
      this.toast.error('Could not accept this offer.');
    } finally {
      this.respondingId.set(null);
    }
  }

  async declineOffer(application: MyApplication): Promise<void> {
    this.respondingId.set(application.id);
    try {
      await this.candidatePortalService.declineOffer(application.id, this.declineReasonDraft[application.id]?.trim() || null);
      await this.loadOffers();
      this.decliningApplicationId.set(null);
      this.toast.info('Offer declined.');
    } catch {
      this.toast.error('Could not decline this offer.');
    } finally {
      this.respondingId.set(null);
    }
  }

  async downloadOfferLetter(application: MyApplication): Promise<void> {
    try {
      await this.candidatePortalService.downloadOfferLetter(application.id);
    } catch {
      this.toast.error('Could not download the offer letter.');
    }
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
