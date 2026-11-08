import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { isImageFile, isPreviewable } from './candidate-portal.service';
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
import { CandidatePortalService, CandidateProfile, MyApplication, MyDocumentRequest, MyInterview, MyOffer } from './candidate-portal.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { BrandLogoComponent } from '../../shared/components/brand-logo.component';
import { CareersPage, CareersService } from './careers.service';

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
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, BrandLogoComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, HumanizeStatusPipe, IconComponent, InputComponent, SkeletonComponent, OrgCurrencyPipe],
  templateUrl: './career-portal.component.html',
})
export class CareerPortalComponent implements OnInit {
  private readonly candidatePortalService = inject(CandidatePortalService);
  private readonly candidateAuth = inject(CandidateAuthService);
  private readonly careersService = inject(CareersService);
  private readonly toast = inject(ToastService);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;
  readonly currentYear = new Date().getFullYear();

  loading = signal(true);
  careerPage = signal<CareersPage | null>(null);
  profile = signal<CandidateProfile | null>(null);
  applications = signal<MyApplication[]>([]);

  form = { firstName: '', lastName: '', phone: '' };
  saving = signal(false);
  uploadingResume = signal(false);

  offersByApplication = signal<Record<string, MyOffer | null>>({});
  decliningApplicationId = signal<string | null>(null);
  respondingId = signal<string | null>(null);
  declineReasonDraft: Record<string, string> = {};

  interviewsByApplication = signal<Record<string, MyInterview[]>>({});
  expandedInterviewsAppId = signal<string | null>(null);
  loadingInterviewsAppId = signal<string | null>(null);
  documentRequests = signal<MyDocumentRequest[]>([]);
  respondingInterviewId = signal<string | null>(null);
  uploadingDocRequestId = signal<string | null>(null);
  reviewingDocRequestId = signal<string | null>(null);
  removingDocRequestId = signal<string | null>(null);
  submittingDocuments = signal(false);
  hasAnyPendingDoc = computed(() => this.documentRequests().some((r) => !r.uploadedAt));
  allApplicationsRejected = computed(() =>
    this.applications().length > 0 && this.applications().every((a) => a.stage === 'Rejected')
  );

  readonly isPreviewable = isPreviewable;
  readonly isImageFile = isImageFile;
  previewDocMeta = signal<{ id: string; title: string; fileName: string } | null>(null);
  previewDocLoading = signal(false);
  private previewDocRawUrl = signal<string | null>(null);
  previewDocSafeUrl = computed<SafeResourceUrl | null>(() => {
    const url = this.previewDocRawUrl();
    return url ? this.sanitizer.bypassSecurityTrustResourceUrl(url) : null;
  });

  async ngOnInit(): Promise<void> {
    const [profile, applications, careerPage] = await Promise.all([
      this.candidatePortalService.getMe(),
      this.candidatePortalService.getApplications(),
      this.careersService.getCareersPage(this.organisationId).catch(() => null),
    ]);
    this.careerPage.set(careerPage);
    this.profile.set(profile);
    this.form = { firstName: profile.firstName, lastName: profile.lastName, phone: profile.phone ?? '' };
    this.applications.set(applications);
    this.loading.set(false);
    await this.loadOffers();
    this.candidatePortalService.getMyDocumentRequests().then((r) => this.documentRequests.set(r)).catch(() => {});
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

  interviewsFor(application: MyApplication): MyInterview[] {
    return this.interviewsByApplication()[application.id] ?? [];
  }

  async toggleInterviews(application: MyApplication): Promise<void> {
    if (this.expandedInterviewsAppId() === application.id) {
      this.expandedInterviewsAppId.set(null);
      return;
    }
    this.expandedInterviewsAppId.set(application.id);
    if (this.interviewsByApplication()[application.id]) return;

    this.loadingInterviewsAppId.set(application.id);
    try {
      const interviews = await this.candidatePortalService.getMyInterviews(application.id);
      this.interviewsByApplication.update((m) => ({ ...m, [application.id]: interviews }));
    } finally {
      this.loadingInterviewsAppId.set(null);
    }
  }

  async acceptInterview(interview: MyInterview, application: MyApplication): Promise<void> {
    this.respondingInterviewId.set(interview.id);
    try {
      await this.candidatePortalService.acceptInterview(interview.id);
      const updated = await this.candidatePortalService.getMyInterviews(application.id);
      this.interviewsByApplication.update((m) => ({ ...m, [application.id]: updated }));
    } catch {
      this.toast.error('Could not accept the interview.');
    } finally {
      this.respondingInterviewId.set(null);
    }
  }

  async declineInterview(interview: MyInterview, application: MyApplication): Promise<void> {
    this.respondingInterviewId.set(interview.id);
    try {
      await this.candidatePortalService.declineInterview(interview.id);
      const updated = await this.candidatePortalService.getMyInterviews(application.id);
      this.interviewsByApplication.update((m) => ({ ...m, [application.id]: updated }));
    } catch {
      this.toast.error('Could not decline the interview.');
    } finally {
      this.respondingInterviewId.set(null);
    }
  }

  async openDocPreview(req: MyDocumentRequest): Promise<void> {
    if (!req.originalFileName) return;
    this.previewDocMeta.set({ id: req.id, title: req.title, fileName: req.originalFileName });
    this.previewDocLoading.set(true);
    this.previewDocRawUrl.set(null);
    try {
      const url = await this.candidatePortalService.getDocumentBlobUrl(req.id, req.originalFileName);
      this.previewDocRawUrl.set(url);
    } catch {
      this.toast.error('Could not load document preview.');
      this.previewDocMeta.set(null);
    } finally {
      this.previewDocLoading.set(false);
    }
  }

  async downloadPreviewedDoc(): Promise<void> {
    const meta = this.previewDocMeta();
    if (!meta) return;
    try {
      await this.candidatePortalService.downloadMyDocument(meta.id, meta.fileName);
    } catch {
      this.toast.error('Could not download that document.');
    }
  }

  closeDocPreview(): void {
    const url = this.previewDocRawUrl();
    if (url) URL.revokeObjectURL(url);
    this.previewDocMeta.set(null);
    this.previewDocRawUrl.set(null);
  }

  async reviewDocument(req: MyDocumentRequest): Promise<void> {
    if (!req.originalFileName) return;
    this.reviewingDocRequestId.set(req.id);
    try {
      await this.candidatePortalService.downloadMyDocument(req.id, req.originalFileName);
    } catch {
      this.toast.error('Could not download that document.');
    } finally {
      this.reviewingDocRequestId.set(null);
    }
  }

  async removeDocument(req: MyDocumentRequest): Promise<void> {
    this.removingDocRequestId.set(req.id);
    try {
      await this.candidatePortalService.removeDocument(req.id);
      const updated = await this.candidatePortalService.getMyDocumentRequests();
      this.documentRequests.set(updated);
      this.toast.info('Document removed — you can upload a new one.');
    } catch {
      this.toast.error('Could not remove that document.');
    } finally {
      this.removingDocRequestId.set(null);
    }
  }

  async submitDocuments(): Promise<void> {
    this.submittingDocuments.set(true);
    try {
      await new Promise((r) => setTimeout(r, 400));
      this.toast.success('Documents submitted successfully.');
    } finally {
      this.submittingDocuments.set(false);
    }
  }

  async onDocumentSelected(requestId: string, event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.uploadingDocRequestId.set(requestId);
    try {
      await this.candidatePortalService.uploadDocument(requestId, file);
      const updated = await this.candidatePortalService.getMyDocumentRequests();
      this.documentRequests.set(updated);
      this.toast.success('Document uploaded.');
    } catch {
      this.toast.error('Could not upload that document.');
    } finally {
      this.uploadingDocRequestId.set(null);
      input.value = '';
    }
  }

  signOut(): void {
    this.candidateAuth.logout();
    this.router.navigate(['/careers', this.organisationId]);
  }
}
