import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ContractsService, PublicContract, SignRequest } from './contracts.service';
import { SignatureEditorComponent } from '../../shared/components/signature-editor.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { IconComponent } from '../../shared/components/icon.component';

type SignMode = 'type' | 'image' | 'document';
type PageState = 'loading' | 'ready' | 'expired' | 'used' | 'notfound' | 'signed' | 'error';

@Component({
  selector: 'app-contract-sign',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, CurrencyPipe, DatePipe,
    SignatureEditorComponent, ButtonComponent, InputComponent, IconComponent],
  template: `
    <div class="h-screen overflow-y-auto bg-bg">

      <!-- Branded header — same gradient as the auth page -->
      <header class="sticky top-0 z-10 relative overflow-hidden bg-gradient-to-r from-[#1e3a8a] via-[#4f46e5] to-[#7c3aed] px-6 py-4 shadow-lg">
        <div class="pointer-events-none absolute inset-0 opacity-[0.06] [background-image:radial-gradient(circle,white_1px,transparent_1px)] [background-size:24px_24px]"></div>
        <div class="relative mx-auto flex max-w-3xl items-center justify-between gap-4">
          <!-- Org identity -->
          @if (contract()) {
            <div class="flex items-center gap-3">
              @if (contract()!.orgLogoUrl) {
                <img [src]="contract()!.orgLogoUrl!" alt="Organisation logo"
                  class="h-10 w-auto max-w-[120px] shrink-0 object-contain mix-blend-screen" />
              } @else {
                <div class="flex size-10 shrink-0 items-center justify-center rounded-xl bg-white/20 backdrop-blur text-[15px] font-bold text-white">
                  {{ orgInitials() }}
                </div>
              }
              <div>
                <p class="text-[15px] font-bold leading-tight text-white">{{ contract()!.orgName }}</p>
                <p class="text-[11px] font-medium text-white/55">Contract Signing Portal</p>
              </div>
            </div>
          } @else {
            <div class="flex items-center gap-3">
              <div class="size-10 rounded-xl bg-white/20"></div>
              <div class="space-y-1.5">
                <div class="h-3.5 w-32 rounded bg-white/20"></div>
                <div class="h-2.5 w-24 rounded bg-white/10"></div>
              </div>
            </div>
          }
          <!-- Contract number -->
          @if (contract()) {
            <div class="flex items-center gap-3">
              <div class="hidden flex-col items-end sm:flex">
                <span class="text-[10px] font-semibold uppercase tracking-wider text-white/55">Contract</span>
                <span class="text-[13px] font-bold text-white">{{ contract()!.contractNumber }}</span>
              </div>
              <div class="flex size-9 items-center justify-center rounded-xl bg-white/15 backdrop-blur">
                <app-icon name="file-text" [size]="4" class="text-white" />
              </div>
            </div>
          }
        </div>
      </header>

      <!-- Terminal / loading states — full-height centered -->
      @if (state() !== 'ready') {
        <div class="flex min-h-[calc(100vh-72px)] items-center justify-center px-4 py-12">

          @if (state() === 'loading') {
            <div class="flex flex-col items-center gap-3">
              <div class="size-8 animate-spin rounded-full border-[3px] border-primary border-t-transparent"></div>
              <p class="text-[13px] text-fg-muted">Loading contract…</p>
            </div>
          }

          @if (state() !== 'loading') {
            <div class="w-full max-w-sm overflow-hidden rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)]">

              <!-- Coloured top strip -->
              <div [class]="stateAccent()" class="h-1.5"></div>

              <div class="px-8 py-10 text-center">
                <!-- Icon -->
                <div [class]="'mx-auto mb-5 flex size-16 items-center justify-center rounded-[5px] ' + stateIconBg()">
                  <app-icon [name]="stateIcon()" [size]="7" [class]="stateIconColor()" />
                </div>

                <h2 class="text-[18px] font-semibold text-fg">{{ stateTitle() }}</h2>
                <p class="mt-2 text-[13px] leading-relaxed text-fg-muted">{{ stateMessage() }}</p>

                @if (state() === 'signed') {
                  <div class="mt-6 rounded-xl border border-border bg-surface-hover px-4 py-3 text-left">
                    <p class="text-[11px] font-semibold uppercase tracking-wider text-fg-muted">Contract</p>
                    <p class="mt-0.5 text-[14px] font-medium text-fg">{{ contract()?.contractNumber }}</p>
                  </div>
                }
              </div>

              <div class="border-t border-border px-8 py-4 text-center">
                <p class="text-[11px] text-fg-muted">Powered by <strong class="text-fg">StackKit Labs</strong> · ERP Platform</p>
              </div>
            </div>
          }

        </div>
      }

      <!-- Ready to sign -->
      @if (state() === 'ready' && contract()) {
        <div class="mx-auto max-w-3xl px-4 py-8">
          <div class="space-y-5">

            <!-- Sender context -->
            <div class="flex items-center gap-2 text-[13px] text-fg-muted">
              <app-icon name="building" [size]="3.5" />
              <span>Sent by <strong class="text-fg">{{ contract()!.orgName }}</strong> for your signature</span>
            </div>

            <!-- Contract summary -->
            <div class="overflow-hidden rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)]">
              <div class="border-b border-border px-6 py-4">
                <div class="flex items-start justify-between gap-4">
                  <div>
                    <h2 class="text-[17px] font-semibold text-fg">{{ contract()!.title }}</h2>
                    <p class="mt-0.5 text-[13px] text-fg-muted">{{ contract()!.contractType }} Agreement</p>
                  </div>
                  <span class="shrink-0 rounded-full border border-border bg-surface-hover px-2.5 py-1 text-[11px] font-mono font-medium text-fg-muted">
                    {{ contract()!.contractNumber }}
                  </span>
                </div>
              </div>
              <div class="grid grid-cols-2 gap-px bg-border sm:grid-cols-4">
                @for (kv of contractKpis(); track kv.label) {
                  <div class="bg-surface px-5 py-4">
                    <div class="mb-1 text-[10px] font-semibold uppercase tracking-wider text-fg-muted">{{ kv.label }}</div>
                    <div class="text-[14px] font-semibold text-fg">{{ kv.value }}</div>
                    @if (kv.sub) { <div class="mt-0.5 text-[11px] text-fg-muted">{{ kv.sub }}</div> }
                  </div>
                }
              </div>
              @if (contract()!.notes) {
                <div class="border-t border-border px-6 py-4">
                  <p class="text-[11px] font-semibold uppercase tracking-wider text-fg-muted">Notes</p>
                  <p class="mt-1 text-[13px] text-fg">{{ contract()!.notes }}</p>
                </div>
              }
              @if (contract()!.lines.length > 0) {
                <div class="border-t border-border px-6 py-4">
                  <p class="mb-3 text-[11px] font-semibold uppercase tracking-wider text-fg-muted">Line Items</p>
                  <div class="overflow-x-auto">
                    <table class="app-table">
                      <thead>
                        <tr>
                          <th>Description</th>
                          <th class="text-right">Qty</th>
                          <th class="text-right">Unit Price</th>
                          <th class="text-right">Amount</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (line of contract()!.lines; track line.id) {
                          <tr>
                            <td>{{ line.description }}</td>
                            <td class="text-right tabular-nums">{{ line.qty }}</td>
                            <td class="text-right tabular-nums">{{ line.unitPrice | currency:'INR':'symbol':'1.2-2' }}</td>
                            <td class="text-right tabular-nums font-medium">{{ line.amount | currency:'INR':'symbol':'1.2-2' }}</td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                </div>
              }
            </div>

            <!-- Org signature (if already signed) -->
            @if (contract()!.orgSignatureType) {
              <div class="overflow-hidden rounded-[5px] border border-border bg-surface px-6 py-5 shadow-[var(--shadow-card)]">
                <p class="mb-3 text-[11px] font-semibold uppercase tracking-wider text-fg-muted">Signed by {{ contract()!.orgName }}</p>
                @if (contract()!.orgSignatureType === 'image' && contract()!.orgSignatureData) {
                  <img [src]="contract()!.orgSignatureData!" class="max-h-14 object-contain" alt="Organisation signature" />
                } @else if (contract()!.orgSignatureType === 'text' && contract()!.orgSignatureName) {
                  <span class="text-primary" style="font-family:Georgia,serif;font-style:italic;font-size:26px">{{ contract()!.orgSignatureName }}</span>
                }
                @if (contract()!.orgSignedAt) {
                  <p class="mt-2 text-[12px] text-fg-muted">Signed on {{ contract()!.orgSignedAt! | date:'mediumDate' }}</p>
                }
              </div>
            }

            <!-- Download PDF -->
            <div class="flex items-center justify-between overflow-hidden rounded-[5px] border border-border bg-surface px-6 py-4 shadow-[var(--shadow-card)]">
              <div>
                <p class="text-[14px] font-medium text-fg">Download contract PDF</p>
                <p class="text-[12px] text-fg-muted">Review the full contract before signing</p>
              </div>
              <a [href]="pdfUrl()" target="_blank">
                <app-button variant="secondary">
                  <app-icon name="download" [size]="3.5" />
                  Download PDF
                </app-button>
              </a>
            </div>

            <!-- Signature form card -->
            <div class="overflow-hidden rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)]">
              <div class="border-b border-border px-6 py-5">
                <h3 class="text-[16px] font-semibold text-fg">Your Signature</h3>
                <p class="mt-0.5 text-[13px] text-fg-muted">Choose how you want to sign this contract</p>
              </div>

              <!-- Mode tabs -->
              <div class="border-b border-border bg-surface-hover px-4 py-2">
                <div class="inline-flex rounded-[5px] border border-border bg-surface p-1">
                  @for (m of modes; track m.id) {
                    <button type="button" (click)="setMode(m.id)"
                      [class]="signMode() === m.id
                        ? 'rounded-[3px] bg-primary px-4 py-1.5 text-[12px] font-medium text-white transition-colors'
                        : 'rounded-[3px] px-4 py-1.5 text-[12px] font-medium text-fg-muted transition-colors hover:text-fg'">
                      {{ m.label }}
                    </button>
                  }
                </div>
              </div>

              <div class="px-6 py-5">

                <!-- Type signature -->
                @if (signMode() === 'type') {
                  <div class="space-y-4">
                    <app-input label="Full legal name" [(ngModel)]="typedName" placeholder="Type your full name here" />
                    @if (typedName.trim()) {
                      <div class="flex min-h-[80px] items-center justify-center rounded-xl border border-border bg-surface-hover">
                        <span class="text-primary" style="font-family:Georgia,serif;font-style:italic;font-size:28px;letter-spacing:0.03em">{{ typedName }}</span>
                      </div>
                      <p class="text-[12px] text-fg-muted">This will appear as your authorised signature on the contract.</p>
                    }
                  </div>
                }

                <!-- Upload signature image -->
                @if (signMode() === 'image') {
                  <div class="space-y-4">
                    @if (!signImageUrl()) {
                      <label class="flex cursor-pointer flex-col items-center gap-3 rounded-xl border-2 border-dashed border-border bg-surface-hover px-6 py-10 text-center transition-colors hover:border-primary hover:bg-primary/5">
                        <app-icon name="arrow-up" [size]="8" class="text-fg-muted" />
                        <div>
                          <p class="text-[14px] font-medium text-fg">Upload your signature image</p>
                          <p class="mt-0.5 text-[12px] text-fg-muted">PNG or JPG · transparent background recommended</p>
                        </div>
                        <input type="file" accept="image/*" class="hidden" (change)="onImageUpload($event)" />
                      </label>
                    } @else if (imageEditing()) {
                      <app-signature-editor [src]="signImageUrl()!" (applied)="onImageApplied($event)" />
                      <button type="button" (click)="signImageUrl.set(null); imageEditing.set(false)"
                        class="flex items-center gap-1 text-[12px] text-fg-muted hover:text-danger">
                        <app-icon name="x" [size]="3.5" /> Upload a different image
                      </button>
                    } @else {
                      <div class="overflow-hidden rounded-xl border border-border">
                        <div class="flex items-center justify-between border-b border-border bg-surface-hover px-4 py-2">
                          <span class="flex items-center gap-1.5 text-[12px] font-medium text-success">
                            <app-icon name="check-circle" [size]="3.5" /> Edits applied
                          </span>
                          <div class="flex items-center gap-3">
                            <button type="button" (click)="imageEditing.set(true)" class="text-[12px] text-primary hover:underline">Re-edit</button>
                            <span class="text-fg-subtle">·</span>
                            <button type="button" (click)="signImageUrl.set(null)" class="text-[12px] text-fg-muted hover:text-danger">Remove</button>
                          </div>
                        </div>
                        <div class="checker flex items-center justify-center px-6 py-5">
                          <img [src]="signImageUrl()!" class="max-h-20 max-w-full object-contain" alt="Signature" />
                        </div>
                      </div>
                    }
                  </div>
                }

                <!-- Sign & re-upload -->
                @if (signMode() === 'document') {
                  <div class="space-y-4">
                    <div class="rounded-xl border border-border bg-surface-hover p-4 space-y-3">
                      @for (step of docSteps; track step.n) {
                        <div class="flex items-start gap-3">
                          <span class="flex size-6 shrink-0 items-center justify-center rounded-full bg-primary-bg text-[12px] font-bold text-primary">{{ step.n }}</span>
                          <div>
                            <p class="text-[13px] font-medium text-fg">{{ step.title }}</p>
                            <p class="text-[12px] text-fg-muted">{{ step.desc }}</p>
                          </div>
                        </div>
                      }
                    </div>
                    @if (!signedDocUrl()) {
                      <label class="flex cursor-pointer flex-col items-center gap-3 rounded-xl border-2 border-dashed border-border bg-surface-hover px-6 py-8 text-center transition-colors hover:border-primary hover:bg-primary/5">
                        <app-icon name="arrow-up" [size]="7" class="text-fg-muted" />
                        <div>
                          <p class="text-[14px] font-medium text-fg">Upload signed document</p>
                          <p class="mt-0.5 text-[12px] text-fg-muted">PDF, PNG or JPG</p>
                        </div>
                        <input type="file" accept=".pdf,image/*" class="hidden" (change)="onDocUpload($event)" />
                      </label>
                    } @else {
                      <div class="flex items-center justify-between rounded-xl border border-border bg-success-bg px-4 py-3">
                        <span class="flex items-center gap-2 text-[13px] font-medium text-success">
                          <app-icon name="check-circle" [size]="4" /> Signed document uploaded
                        </span>
                        <button type="button" (click)="signedDocUrl.set(null)" class="text-[12px] text-fg-muted hover:text-danger">Remove</button>
                      </div>
                    }
                  </div>
                }
              </div>

              <!-- Submit footer -->
              <div class="border-t border-border bg-surface-hover px-6 py-4">
                @if (submitError()) {
                  <p class="mb-3 rounded-lg border border-danger-bg bg-danger-bg px-4 py-2 text-[13px] text-danger">{{ submitError() }}</p>
                }
                <div class="flex flex-col items-start gap-3 sm:flex-row sm:items-center sm:justify-between">
                  <p class="text-[12px] text-fg-muted">By clicking "Sign Contract" you agree to sign this contract electronically.</p>
                  <app-button [disabled]="!canSubmit() || submitting()" (click)="submit()">
                    @if (submitting()) { Signing… } @else { Sign Contract }
                  </app-button>
                </div>
              </div>
            </div>

            <!-- Powered-by footer -->
            <p class="pb-4 text-center text-[11px] text-fg-muted">
              Powered by <strong>StackKit Labs</strong> · ERP Platform
            </p>

          </div>
        </div>
      }

    </div>
  `,
  styles: [`
    .checker {
      background-image: linear-gradient(45deg, #e5e7eb 25%, transparent 25%),
        linear-gradient(-45deg, #e5e7eb 25%, transparent 25%),
        linear-gradient(45deg, transparent 75%, #e5e7eb 75%),
        linear-gradient(-45deg, transparent 75%, #e5e7eb 75%);
      background-size: 14px 14px;
      background-position: 0 0, 0 7px, 7px -7px, -7px 0px;
    }
  `],
})
export class ContractSignComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private svc = inject(ContractsService);

  token = '';
  state = signal<PageState>('loading');
  contract = signal<PublicContract | null>(null);
  pdfUrl = signal('');

  signMode = signal<SignMode>('type');
  typedName = '';
  signImageUrl = signal<string | null>(null);
  imageEditing = signal(false);
  signedDocUrl = signal<string | null>(null);
  signedDocBase64 = signal<string | null>(null);

  submitting = signal(false);
  submitError = signal<string | null>(null);

  modes = [
    { id: 'type' as SignMode, label: 'Type Signature' },
    { id: 'image' as SignMode, label: 'Upload Signature' },
    { id: 'document' as SignMode, label: 'Sign & Re-upload' },
  ];

  orgInitials(): string {
    const name = this.contract()?.orgName ?? '';
    return name.split(/\s+/).slice(0, 2).map(w => w[0]).join('').toUpperCase();
  }

  stateIcon(): 'check-circle' | 'clock' | 'alert-circle' {
    if (this.state() === 'signed' || this.state() === 'used') return 'check-circle';
    if (this.state() === 'expired') return 'clock';
    return 'alert-circle';
  }
  stateIconBg(): string {
    if (this.state() === 'signed' || this.state() === 'used') return 'bg-success-bg';
    if (this.state() === 'expired') return 'bg-warning-bg';
    return 'bg-danger-bg';
  }
  stateIconColor(): string {
    if (this.state() === 'signed' || this.state() === 'used') return 'text-success';
    if (this.state() === 'expired') return 'text-warning';
    return 'text-danger';
  }
  stateAccent(): string {
    if (this.state() === 'signed' || this.state() === 'used') return 'bg-success';
    if (this.state() === 'expired') return 'bg-warning';
    return 'bg-danger';
  }
  stateTitle(): string {
    if (this.state() === 'signed') return 'Contract signed successfully';
    if (this.state() === 'used') return 'Contract already signed';
    if (this.state() === 'expired') return 'Signing link expired';
    if (this.state() === 'notfound') return 'Link not found';
    return 'Something went wrong';
  }
  stateMessage(): string {
    if (this.state() === 'signed') return 'Thank you — the contract has been signed and is now active.';
    if (this.state() === 'used') return 'This contract has already been signed. No further action is needed.';
    if (this.state() === 'expired') return `This link has expired. Please contact ${this.contract()?.orgName ?? 'the sender'} to request a new signing link.`;
    if (this.state() === 'notfound') return 'This signing link is invalid or has been removed. Please contact the sender for a new link.';
    return 'An unexpected error occurred. Please try again or contact the sender.';
  }

  readonly docSteps = [
    { n: 1, title: 'Download and print the contract', desc: 'Click the "Download PDF" button above to get the contract.' },
    { n: 2, title: 'Sign the printed document', desc: 'Sign and date the document, then scan or photograph it.' },
    { n: 3, title: 'Upload the signed document below', desc: 'Upload the scanned/photographed signed copy.' },
  ];

  readonly contractKpis = computed(() => {
    const c = this.contract();
    if (!c) return [];
    const fmt = (v: number) => new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', minimumFractionDigits: 2 }).format(v);
    const fmtDate = (s: string | null) => s ? new Date(s).toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' }) : null;
    return [
      { label: 'Party', value: c.partyName, sub: c.partyType },
      { label: 'Value', value: fmt(c.value), sub: null },
      { label: 'Start Date', value: fmtDate(c.startDate) ?? '—', sub: null },
      { label: 'End Date', value: fmtDate(c.endDate) ?? 'No expiry', sub: null },
    ];
  });

  async ngOnInit() {
    this.token = this.route.snapshot.paramMap.get('token') ?? '';
    this.pdfUrl.set(this.svc.getPublicPdfUrl(this.token));
    try {
      const pub = await this.svc.getPublicContract(this.token);
      this.contract.set(pub);
      if (pub.isUsed) { this.state.set('used'); return; }
      if (pub.isExpired) { this.state.set('expired'); return; }
      this.state.set('ready');
    } catch (e: any) {
      if (e?.status === 404) this.state.set('notfound');
      else this.state.set('error');
    }
  }

  setMode(m: SignMode) {
    this.signMode.set(m);
    this.typedName = '';
    this.signImageUrl.set(null);
    this.imageEditing.set(false);
    this.signedDocUrl.set(null);
    this.signedDocBase64.set(null);
    this.submitError.set(null);
  }

  onImageUpload(event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => { this.signImageUrl.set(reader.result as string); this.imageEditing.set(true); };
    reader.readAsDataURL(file);
  }

  onImageApplied(dataUrl: string) { this.signImageUrl.set(dataUrl); this.imageEditing.set(false); }

  onDocUpload(event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      const data = reader.result as string;
      this.signedDocBase64.set(data);
      this.signedDocUrl.set(file.name);
    };
    reader.readAsDataURL(file);
  }

  canSubmit(): boolean {
    if (this.signMode() === 'type') return !!this.typedName.trim();
    if (this.signMode() === 'image') return !!this.signImageUrl() && !this.imageEditing();
    if (this.signMode() === 'document') return !!this.signedDocBase64();
    return false;
  }

  async submit() {
    this.submitError.set(null);
    this.submitting.set(true);
    let payload: SignRequest;
    if (this.signMode() === 'type') {
      payload = { signatureType: 'text', signatureName: this.typedName.trim(), signatureData: null };
    } else if (this.signMode() === 'image') {
      payload = { signatureType: 'image', signatureName: null, signatureData: this.signImageUrl() };
    } else {
      payload = { signatureType: 'document', signatureName: null, signatureData: this.signedDocBase64() };
    }
    try {
      await this.svc.signPublicContract(this.token, payload);
      this.state.set('signed');
    } catch (e: any) {
      this.submitError.set(e?.error?.error ?? 'Failed to submit signature. Please try again.');
    } finally {
      this.submitting.set(false);
    }
  }
}
