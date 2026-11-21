import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ContractsService, ApprovalPolicy, Contract, ContractHistoryEntry, ContractAmendment, SignRequest } from './contracts.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { SignatureEditorComponent } from '../../shared/components/signature-editor.component';

@Component({
  selector: 'app-contract-detail',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, CurrencyPipe, DatePipe,
    PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent,
    BadgeComponent, IconComponent, ModalComponent, SignatureEditorComponent],
  template: `
    <div class="space-y-6">
      @if (loading()) {
        <div class="space-y-6">
          <app-skeleton class="h-14 rounded-2xl" />
          <div class="grid gap-6 lg:grid-cols-3">
            <app-skeleton class="h-56 rounded-2xl lg:col-span-2" />
            <app-skeleton class="h-56 rounded-2xl" />
          </div>
          <app-skeleton class="h-48 rounded-2xl" />
          <app-skeleton class="h-64 rounded-2xl" />
        </div>
      } @else if (!contract()) {
        <div class="flex flex-col items-center justify-center py-24 text-center">
          <app-icon name="file-text" [size]="12" class="mb-4 text-fg-muted" />
          <p class="text-[15px] font-medium text-fg">Contract not found</p>
          <p class="mt-1 text-[13px] text-fg-muted">This contract may have been deleted or you don't have access.</p>
          <app-button class="mt-4" variant="secondary" routerLink="/contracts/list">Back to Contracts</app-button>
        </div>
      } @else {
        @let c = contract()!;

        <!-- Page header -->
        <app-page-header [title]="c.title" [subtitle]="c.contractNumber">
          <div class="flex items-center gap-2 flex-wrap">
            <app-badge [tone]="statusTone(c.status)">{{ statusLabel(c.status) }}</app-badge>
            <app-button variant="secondary" (click)="svc.downloadPdf(c.id)">
              <app-icon name="download" [size]="3.5" /> PDF
            </app-button>
            <app-button variant="secondary" (click)="openEmail()">
              <app-icon name="mail" [size]="3.5" /> Email
            </app-button>
            <app-button variant="secondary" routerLink="/contracts/list">
              <app-icon name="list" [size]="3.5" /> All Contracts
            </app-button>
            @if (c.status === 'Active') {
              <app-button variant="secondary" (click)="openAmend()">
                <app-icon name="edit" [size]="3.5" /> Amend
              </app-button>
            }
            @if (c.status !== 'Terminated' && c.status !== 'Active') {
              <app-button variant="danger" (click)="confirmTerminate = true">
                <app-icon name="x-circle" [size]="3.5" /> Terminate
              </app-button>
            }
          </div>
        </app-page-header>

        <!-- Info + Signatures -->
        <div class="grid gap-6 lg:grid-cols-3">

          <!-- Contract details -->
          <app-card class="lg:col-span-2">
            <div class="border-b border-border px-5 py-3.5">
              <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Contract Details</h2>
            </div>
            <div class="grid grid-cols-2 gap-x-8 gap-y-4 px-5 py-5 sm:grid-cols-3">
              <div>
                <p class="text-[10px] font-semibold uppercase tracking-[.7px] text-fg-muted">Party</p>
                <p class="mt-1 text-[13px] font-medium text-fg">{{ c.partyName }}</p>
                <p class="text-[11px] text-fg-muted">{{ c.partyType }}</p>
              </div>
              <div>
                <p class="text-[10px] font-semibold uppercase tracking-[.7px] text-fg-muted">Type</p>
                <p class="mt-1 text-[13px] font-medium text-fg">{{ c.contractType }}</p>
              </div>
              <div>
                <p class="text-[10px] font-semibold uppercase tracking-[.7px] text-fg-muted">Value</p>
                <p class="mt-1 text-[13px] font-semibold text-fg">{{ c.value | currency:'INR':'symbol':'1.2-2' }}</p>
              </div>
              <div>
                <p class="text-[10px] font-semibold uppercase tracking-[.7px] text-fg-muted">Start Date</p>
                <p class="mt-1 text-[13px] text-fg">{{ c.startDate | date:'mediumDate' }}</p>
              </div>
              <div>
                <p class="text-[10px] font-semibold uppercase tracking-[.7px] text-fg-muted">End Date</p>
                <p class="mt-1 text-[13px] text-fg">{{ c.endDate ? (c.endDate | date:'mediumDate') : '—' }}</p>
              </div>
              <div>
                <p class="text-[10px] font-semibold uppercase tracking-[.7px] text-fg-muted">Renewal Alert</p>
                <p class="mt-1 text-[13px] text-fg">{{ c.renewalAlertDays }} days before</p>
              </div>
              <div>
                <p class="text-[10px] font-semibold uppercase tracking-[.7px] text-fg-muted">Created</p>
                <p class="mt-1 text-[13px] text-fg">{{ c.createdAt | date:'mediumDate' }}</p>
              </div>
            </div>
            @if (c.notes) {
              <div class="border-t border-border px-5 py-4">
                <p class="mb-1.5 text-[10px] font-semibold uppercase tracking-[.7px] text-fg-muted">Notes</p>
                <div class="prose-sm text-[13px] text-fg [&_ul]:list-disc [&_ul]:pl-5 [&_ol]:list-decimal [&_ol]:pl-5 [&_li]:my-0.5 [&_h1]:text-base [&_h1]:font-bold [&_h2]:text-sm [&_h2]:font-semibold [&_blockquote]:border-l-2 [&_blockquote]:border-border [&_blockquote]:pl-3 [&_blockquote]:text-fg-muted"
                  [innerHTML]="c.notes"></div>
              </div>
            }
          </app-card>

          <!-- Signatures -->
          <app-card>
            <div class="border-b border-border px-5 py-3.5">
              <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Signatures</h2>
            </div>
            <div class="divide-y divide-border">
              <!-- Org signature -->
              <div class="px-5 py-4">
                <p class="mb-2 text-[11px] font-semibold text-fg-muted">Our Organisation</p>
                @if (c.signedAt) {
                  <div class="space-y-1.5">
                    @if (c.signatureType === 'text' && c.signatureName) {
                      <p class="font-['Georgia',serif] text-[20px] leading-tight text-primary">{{ c.signatureName }}</p>
                    } @else if (c.signatureType === 'image' && c.signatureData) {
                      <img [src]="c.signatureData" alt="Organisation signature" class="h-12 max-w-full object-contain" />
                    }
                    <p class="text-[11px] text-fg-muted">Signed {{ c.signedAt | date:'mediumDate' }}</p>
                  </div>
                } @else {
                  <div class="flex items-center justify-between">
                    <p class="text-[12px] text-fg-muted italic">Not yet signed</p>
                    @if (c.status !== 'Terminated' && !approvalRequiredFor(c)) {
                      <app-button variant="secondary" (click)="openSign()">Sign</app-button>
                    }
                  </div>
                }
              </div>
              <!-- Party signature -->
              <div class="px-5 py-4">
                <p class="mb-2 text-[11px] font-semibold text-fg-muted">{{ c.partyName }}</p>
                @if (c.partySignedAt) {
                  <div class="space-y-1.5">
                    @if (c.partySignatureType === 'text' && c.partySignatureName) {
                      <p class="font-['Georgia',serif] text-[20px] leading-tight text-primary">{{ c.partySignatureName }}</p>
                    } @else if (c.partySignatureType === 'image' && c.partySignatureData) {
                      <img [src]="c.partySignatureData" alt="Party signature" class="h-12 max-w-full object-contain" />
                    }
                    <p class="text-[11px] text-fg-muted">Signed {{ c.partySignedAt | date:'mediumDate' }}</p>
                  </div>
                } @else {
                  <div class="flex items-center justify-between">
                    <p class="text-[12px] text-fg-muted italic">Not yet signed</p>
                    @if (c.status !== 'Terminated') {
                      <app-button variant="secondary" (click)="openSendForSig()">Send Link</app-button>
                    }
                  </div>
                }
              </div>
            </div>
          </app-card>
        </div>

        <!-- Line Items -->
        @if (c.lines.length > 0) {
          <app-card>
            <div class="border-b border-border px-5 py-3.5">
              <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Line Items</h2>
            </div>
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
                  @for (line of c.lines; track line.id) {
                    <tr>
                      <td class="text-fg">{{ line.description }}</td>
                      <td class="text-right tabular-nums text-fg-muted">{{ line.qty }}</td>
                      <td class="text-right tabular-nums text-fg-muted">{{ line.unitPrice | currency:'INR':'symbol':'1.2-2' }}</td>
                      <td class="text-right tabular-nums font-medium text-fg">{{ line.amount | currency:'INR':'symbol':'1.2-2' }}</td>
                    </tr>
                  }
                </tbody>
                <tfoot>
                  <tr>
                    <td colspan="3" class="text-right text-[12px] font-semibold text-fg-muted">Total</td>
                    <td class="text-right tabular-nums text-[13px] font-bold text-fg">
                      {{ c.value | currency:'INR':'symbol':'1.2-2' }}
                    </td>
                  </tr>
                </tfoot>
              </table>
            </div>
          </app-card>
        }

        <!-- Amendments -->
        @if (amendments().length > 0) {
          <app-card>
            <div class="border-b border-border px-5 py-3.5">
              <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Amendment History</h2>
            </div>
            <div class="overflow-x-auto">
              <table class="app-table">
                <thead>
                  <tr>
                    <th>Ver.</th>
                    <th>Type</th>
                    <th>Description</th>
                    <th>Amended By</th>
                    <th>Date</th>
                  </tr>
                </thead>
                <tbody>
                  @for (a of amendments(); track a.id) {
                    <tr>
                      <td class="tabular-nums font-semibold text-fg">v{{ a.versionNumber }}</td>
                      <td>
                        <span [class]="a.changeType === 'Major'
                          ? 'inline-flex items-center rounded px-1.5 py-0.5 text-[10px] font-semibold bg-warning/10 text-warning'
                          : 'inline-flex items-center rounded px-1.5 py-0.5 text-[10px] font-semibold bg-primary/10 text-primary'">
                          {{ a.changeType }}
                        </span>
                      </td>
                      <td class="text-fg">{{ a.description }}</td>
                      <td class="text-fg-muted">{{ a.amendedBy || '—' }}</td>
                      <td class="tabular-nums text-fg-muted">{{ a.amendedAt | date:'dd MMM yyyy' }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          </app-card>
        }

        <!-- History -->
        <app-card>
          <div class="border-b border-border px-5 py-3.5">
            <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Activity History</h2>
          </div>
          @if (historyLoading()) {
            <div class="px-5 py-4 space-y-3">
              @for (i of [1,2,3]; track i) {
                <div class="flex gap-3">
                  <app-skeleton class="size-8 rounded-full shrink-0" />
                  <app-skeleton class="h-8 flex-1 rounded-lg" />
                </div>
              }
            </div>
          } @else if (history().length === 0) {
            <div class="px-5 py-8 text-center text-[13px] text-fg-muted">No history recorded yet.</div>
          } @else {
            <div class="px-5 py-4">
              <div class="relative">
                <div class="absolute left-[15px] top-2 bottom-2 w-px bg-border"></div>
                <div class="space-y-4">
                  @for (h of history(); track h.id; let last = $last) {
                    <div class="relative flex gap-3">
                      <span class="relative z-10 flex size-8 shrink-0 items-center justify-center rounded-full bg-surface border border-border text-[14px]">
                        {{ historyEventIcon(h.eventType) }}
                      </span>
                      <div class="min-w-0 flex-1 pt-1">
                        <p class="text-[13px] font-medium text-fg">{{ h.description }}</p>
                        <div class="mt-0.5 flex items-center gap-1.5 text-[11px] text-fg-muted">
                          @if (h.actor) {
                            <span>{{ h.actor }}</span>
                            @if (h.eventType === 'Approved' || h.eventType === 'SignedByOrg') {
                              <span class="inline-flex items-center rounded px-1 py-px text-[9px] font-semibold uppercase tracking-wide bg-primary/10 text-primary">Org</span>
                            }
                            @if (h.eventType === 'SignedByParty') {
                              <span class="inline-flex items-center rounded px-1 py-px text-[9px] font-semibold uppercase tracking-wide bg-green-100 text-green-700">Party</span>
                            }
                            <span>·</span>
                          }
                          <span>{{ h.occurredAt | date:'dd MMM yyyy, HH:mm' }}</span>
                        </div>
                      </div>
                    </div>
                  }
                </div>
              </div>
            </div>
          }
        </app-card>
      }
    </div>

    <!-- Sign Modal -->
    @if (signModalOpen()) {
      <app-modal title="Sign Contract" icon="edit" (close)="signModalOpen.set(false)" maxWidth="420px">
        <div class="space-y-4">
          <div class="mb-3 inline-flex rounded-[5px] border border-border bg-surface-hover p-1">
            <button type="button" (click)="signMode.set('type'); signImageUrl.set(null)"
              [class]="signMode() === 'type'
                ? 'rounded-[3px] bg-primary px-3 py-1 text-[12px] font-medium text-white'
                : 'rounded-[3px] px-3 py-1 text-[12px] text-fg-muted hover:text-fg'">Type</button>
            <button type="button" (click)="signMode.set('upload'); signImageUrl.set(null)"
              [class]="signMode() === 'upload'
                ? 'rounded-[3px] bg-primary px-3 py-1 text-[12px] font-medium text-white'
                : 'rounded-[3px] px-3 py-1 text-[12px] text-fg-muted hover:text-fg'">Upload Image</button>
          </div>
          @if (signMode() === 'type') {
            <input type="text" [(ngModel)]="signName" placeholder="Type your full name"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            @if (signName.trim()) {
              <p class="font-['Georgia',serif] text-[22px] text-primary">{{ signName }}</p>
            }
          } @else {
            @if (!signImageUrl()) {
              <label class="flex flex-col items-center gap-2 rounded-[5px] border-2 border-dashed border-border bg-surface-hover px-4 py-8 cursor-pointer hover:border-primary transition-colors">
                <app-icon name="arrow-up" [size]="8" class="text-fg-muted" />
                <span class="text-[13px] font-medium text-fg">Click to upload signature</span>
                <input type="file" accept="image/*" class="sr-only" (change)="onSignImageUpload($event)" />
              </label>
            } @else if (signImageEditing()) {
              <app-signature-editor [src]="signImageUrl()!" (applied)="onSignImageApplied($event)" (cancelled)="signImageEditing.set(false)" />
            } @else {
              <div class="checker rounded-[5px] border border-border p-3">
                <img [src]="signImageUrl()!" class="h-16 max-w-full object-contain" alt="signature" />
              </div>
              <button type="button" (click)="signImageUrl.set(null)" class="text-[11px] text-danger hover:underline">Remove</button>
            }
          }
        </div>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="signModalOpen.set(false)">Cancel</app-button>
          <app-button [loading]="signing()" [disabled]="signing() || !canSign()" (click)="doSign()">
            <app-icon name="check" [size]="3.5" /> Sign Contract
          </app-button>
        </div>
      </app-modal>
    }

    <!-- Send for Signature Modal -->
    @if (sendForSigOpen()) {
      <app-modal title="Send for Signature" icon="mail" (close)="sendForSigOpen.set(false)" maxWidth="380px">
        <p class="mb-3 text-[13px] text-fg-muted">Enter the party's email address to send them a signing link.</p>
        <input type="email" [(ngModel)]="sendForSigEmail" placeholder="party@example.com"
          class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="sendForSigOpen.set(false)">Cancel</app-button>
          <app-button [loading]="sendingForSig()" [disabled]="sendingForSig() || !sendForSigEmail.trim()" (click)="doSendForSig()">
            <app-icon name="arrow-right" [size]="3.5" /> Send Link
          </app-button>
        </div>
      </app-modal>
    }

    <!-- Email Modal -->
    @if (emailModalOpen()) {
      <app-modal title="Email Contract" icon="mail" (close)="emailModalOpen.set(false)" maxWidth="380px">
        <p class="mb-3 text-[13px] text-fg-muted">Send a copy of this contract as a PDF attachment.</p>
        <input type="email" [(ngModel)]="emailAddress" placeholder="recipient@example.com"
          class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="emailModalOpen.set(false)">Cancel</app-button>
          <app-button [loading]="emailing()" [disabled]="emailing() || !emailAddress.trim()" (click)="doEmail()">
            <app-icon name="arrow-right" [size]="3.5" /> Send Email
          </app-button>
        </div>
      </app-modal>
    }

    <!-- Terminate confirmation -->
    @if (confirmTerminate) {
      <app-modal title="Terminate Contract" icon="x-circle" (close)="confirmTerminate = false" maxWidth="380px">
        <p class="text-[13px] text-fg-muted">This will permanently terminate the contract. This action cannot be undone.</p>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="confirmTerminate = false">Cancel</app-button>
          <app-button variant="danger" [loading]="terminating()" (click)="doTerminate()">Terminate</app-button>
        </div>
      </app-modal>
    }

    <!-- Amend Modal -->
    @if (amendModalOpen()) {
      <app-modal title="Create Amendment" icon="edit" (close)="amendModalOpen.set(false)" maxWidth="480px">
        <div class="space-y-4">
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Change Type</label>
            <div class="inline-flex rounded-[5px] border border-border bg-surface-hover p-1">
              <button type="button" (click)="amendChangeType.set('Minor')"
                [class]="amendChangeType() === 'Minor'
                  ? 'rounded-[3px] bg-primary px-3 py-1 text-[12px] font-medium text-white'
                  : 'rounded-[3px] px-3 py-1 text-[12px] text-fg-muted hover:text-fg'">Minor</button>
              <button type="button" (click)="amendChangeType.set('Major')"
                [class]="amendChangeType() === 'Major'
                  ? 'rounded-[3px] bg-warning px-3 py-1 text-[12px] font-medium text-white'
                  : 'rounded-[3px] px-3 py-1 text-[12px] text-fg-muted hover:text-fg'">Major</button>
            </div>
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Description of Changes *</label>
            <textarea [(ngModel)]="amendDescription" rows="3" placeholder="Describe what changed and why…"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10 resize-none"></textarea>
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Amended By</label>
            <input type="text" [(ngModel)]="amendBy" placeholder="Name of approver / author"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
          </div>
          <p class="text-[12px] text-fg-muted">Leave fields below blank to keep existing values.</p>
          <div class="grid grid-cols-2 gap-3">
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">New Value (optional)</label>
              <input type="number" [(ngModel)]="amendValue" placeholder="e.g. 150000"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">New End Date (optional)</label>
              <input type="date" [(ngModel)]="amendEndDate"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
            </div>
          </div>
        </div>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="amendModalOpen.set(false)">Cancel</app-button>
          <app-button [loading]="amending()" [disabled]="amending() || !amendDescription.trim()" (click)="doAmend()">
            <app-icon name="check" [size]="3.5" /> Save Amendment
          </app-button>
        </div>
      </app-modal>
    }
  `,
})
export class ContractDetailComponent implements OnInit {
  readonly svc = inject(ContractsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  contract = signal<Contract | null>(null);
  loading = signal(true);
  history = signal<ContractHistoryEntry[]>([]);
  historyLoading = signal(false);
  approvalPolicy = signal<ApprovalPolicy | null>(null);
  amendments = signal<ContractAmendment[]>([]);

  amendModalOpen = signal(false);
  amendChangeType = signal<'Minor' | 'Major'>('Minor');
  amendDescription = '';
  amendBy = '';
  amendValue: number | null = null;
  amendEndDate = '';
  amending = signal(false);

  signModalOpen = signal(false);
  signMode = signal<'type' | 'upload'>('type');
  signName = '';
  signImageUrl = signal<string | null>(null);
  signImageEditing = signal(false);
  signing = signal(false);

  sendForSigOpen = signal(false);
  sendForSigEmail = '';
  sendingForSig = signal(false);

  emailModalOpen = signal(false);
  emailAddress = '';
  emailing = signal(false);

  confirmTerminate = false;
  terminating = signal(false);

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) { this.loading.set(false); return; }
    try {
      const [c] = await Promise.all([this.svc.getById(id)]);
      this.contract.set(c);
      this.loadHistory(id);
      this.loadAmendments(id);
      this.svc.getApprovalPolicy().then(p => this.approvalPolicy.set(p)).catch(() => {});
    } catch {
      this.contract.set(null);
    } finally {
      this.loading.set(false);
    }
  }

  private async loadHistory(id: string): Promise<void> {
    this.historyLoading.set(true);
    try { const h = await this.svc.getHistory(id); this.history.set([...h].reverse()); }
    catch { /* non-critical */ }
    finally { this.historyLoading.set(false); }
  }

  private async loadAmendments(id: string): Promise<void> {
    try { this.amendments.set(await this.svc.getAmendments(id)); }
    catch { /* non-critical */ }
  }

  openAmend(): void {
    this.amendDescription = '';
    this.amendBy = '';
    this.amendValue = null;
    this.amendEndDate = '';
    this.amendChangeType.set('Minor');
    this.amendModalOpen.set(true);
  }

  async doAmend(): Promise<void> {
    const c = this.contract();
    if (!c || !this.amendDescription.trim()) return;
    this.amending.set(true);
    try {
      await this.svc.amendContract(c.id, {
        description: this.amendDescription.trim(),
        changeType: this.amendChangeType(),
        amendedBy: this.amendBy.trim() || null,
        title: null,
        notes: null,
        value: this.amendValue || null,
        endDate: this.amendEndDate || null,
      });
      this.toast.success('Amendment recorded.');
      this.amendModalOpen.set(false);
      const updated = await this.svc.getById(c.id);
      this.contract.set(updated);
      await this.loadAmendments(c.id);
      await this.loadHistory(c.id);
    } catch { this.toast.error('Could not save amendment.'); }
    finally { this.amending.set(false); }
  }

  approvalRequiredFor(c: Contract): boolean {
    const p = this.approvalPolicy();
    if (!p || !p.isEnabled) return false;
    if (p.requireAboveValue !== null && c.value < p.requireAboveValue) return false;
    return true;
  }

  statusLabel(s: string): string {
    return s === 'PendingSignature' ? 'Pending Signature'
      : s === 'PendingApproval' ? 'Pending Approval'
      : s;
  }

  statusTone(s: string): 'success' | 'primary' | 'warning' | 'neutral' {
    if (s === 'Active') return 'success';
    if (s === 'Draft' || s === 'PendingApproval') return 'primary';
    if (s === 'PendingSignature' || s === 'Terminated') return 'warning';
    return 'neutral';
  }

  historyEventIcon(type: string): string {
    const map: Record<string, string> = {
      Created: '📄', SubmittedForApproval: '📤', Approved: '✅',
      Rejected: '❌', SignedByOrg: '✍️', SignedByParty: '🤝',
      Terminated: '🚫', Renewed: '🔄',
    };
    return map[type] ?? '•';
  }

  canSign(): boolean {
    return this.signMode() === 'type' ? !!this.signName.trim() : !!this.signImageUrl();
  }

  openSign(): void {
    this.signName = '';
    this.signImageUrl.set(null);
    this.signImageEditing.set(false);
    this.signMode.set('type');
    this.signModalOpen.set(true);
  }

  onSignImageUpload(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => { this.signImageUrl.set(reader.result as string); this.signImageEditing.set(true); };
    reader.readAsDataURL(file);
  }

  onSignImageApplied(dataUrl: string): void {
    this.signImageUrl.set(dataUrl);
    this.signImageEditing.set(false);
  }

  async doSign(): Promise<void> {
    const c = this.contract();
    if (!c || !this.canSign()) return;
    this.signing.set(true);
    const payload: SignRequest = this.signMode() === 'type'
      ? { signatureType: 'text', signatureName: this.signName.trim(), signatureData: null }
      : { signatureType: 'image', signatureName: null, signatureData: this.signImageUrl() };
    try {
      await this.svc.sign(c.id, payload);
      this.toast.success('Contract signed.');
      this.signModalOpen.set(false);
      const updated = await this.svc.getById(c.id);
      this.contract.set(updated);
      await this.loadHistory(c.id);
    } catch { this.toast.error('Could not sign contract.'); }
    finally { this.signing.set(false); }
  }

  openSendForSig(): void { this.sendForSigEmail = ''; this.sendForSigOpen.set(true); }

  async doSendForSig(): Promise<void> {
    const c = this.contract();
    const email = this.sendForSigEmail.trim();
    if (!c || !email) return;
    this.sendingForSig.set(true);
    try {
      await this.svc.sendForSignature(c.id, email);
      this.toast.success('Signing link sent to ' + email);
      this.sendForSigOpen.set(false);
    } catch { this.toast.error('Failed to send signing link.'); }
    finally { this.sendingForSig.set(false); }
  }

  openEmail(): void { this.emailAddress = ''; this.emailModalOpen.set(true); }

  async doEmail(): Promise<void> {
    const c = this.contract();
    const email = this.emailAddress.trim();
    if (!c || !email) return;
    this.emailing.set(true);
    try {
      await this.svc.sendEmail(c.id, email);
      this.toast.success('Contract emailed successfully.');
      this.emailModalOpen.set(false);
    } catch { this.toast.error('Failed to send email.'); }
    finally { this.emailing.set(false); }
  }

  async doTerminate(): Promise<void> {
    const c = this.contract();
    if (!c) return;
    this.terminating.set(true);
    try {
      await this.svc.terminate(c.id);
      this.toast.info('Contract terminated.');
      this.confirmTerminate = false;
      const updated = await this.svc.getById(c.id);
      this.contract.set(updated);
      await this.loadHistory(c.id);
    } catch { this.toast.error('Could not terminate contract.'); }
    finally { this.terminating.set(false); }
  }
}
