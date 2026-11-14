import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { ContractsService, ContractApproval } from './contracts.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { SignatureEditorComponent } from '../../shared/components/signature-editor.component';

@Component({
  selector: 'app-contract-approvals',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule,
    PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent,
    EmptyStateComponent, IconComponent, ModalComponent, BadgeComponent, SignatureEditorComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Contract Approvals" subtitle="Review and approve contracts submitted for authorisation">
        <app-button variant="secondary" routerLink="/contracts/approval-settings">
          <app-icon name="settings" [size]="3.5" /> Settings
        </app-button>
      </app-page-header>

      <!-- Tabs -->
      <div class="flex gap-1 rounded-[5px] border border-border bg-surface-muted p-1 w-fit">
        @for (tab of ['Pending','History']; track tab) {
          <button type="button" (click)="activeTab.set(tab)"
            [class]="activeTab() === tab
              ? 'rounded-[5px] bg-surface px-4 py-1.5 text-[13px] font-medium text-fg shadow-[var(--shadow-card)]'
              : 'rounded-[5px] px-4 py-1.5 text-[13px] text-fg-muted hover:text-fg'">
            {{ tab }}
            @if (tab === 'Pending' && pending().length > 0) {
              <span class="ml-1.5 rounded-full bg-warning px-1.5 py-0.5 text-[10px] font-bold text-white">{{ pending().length }}</span>
            }
          </button>
        }
      </div>

      @if (loading()) {
        <app-card><app-skeleton [rows]="5" /></app-card>
      } @else if (activeTab() === 'Pending') {
        @if (pending().length === 0) {
          <app-card>
            <app-empty-state icon="check-circle"
              title="No pending approvals"
              description="All contracts are up to date. Contracts submitted for approval will appear here." />
          </app-card>
        } @else {
          <app-card>
            <div class="overflow-x-auto">
              <table class="app-table">
                <thead>
                  <tr>
                    <th>Contract</th>
                    <th>Party</th>
                    <th>Type</th>
                    <th class="text-right">Value</th>
                    <th>Requested</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  @for (a of pending(); track a.id) {
                    <tr>
                      <td>
                        <div class="font-medium text-fg">{{ a.title }}</div>
                        <div class="text-[11px] text-fg-muted">{{ a.contractNumber }}</div>
                      </td>
                      <td class="text-fg-muted">{{ a.partyName }}</td>
                      <td><app-badge tone="neutral">{{ a.contractType }}</app-badge></td>
                      <td class="text-right tabular-nums font-medium">{{ a.value | number:'1.2-2' }}</td>
                      <td class="text-fg-muted">{{ a.requestedAt | date:'mediumDate' }}</td>
                      <td class="text-right">
                        <div class="flex items-center justify-end gap-2">
                          <app-button variant="secondary" (click)="openDecide(a, 'approve')">
                            <app-icon name="check" [size]="3.5" /> Approve
                          </app-button>
                          <app-button variant="danger" (click)="openDecide(a, 'reject')">
                            <app-icon name="x" [size]="3.5" /> Reject
                          </app-button>
                        </div>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          </app-card>
        }
      } @else {
        @if (history().length === 0) {
          <app-card>
            <app-empty-state icon="clock"
              title="No approval history"
              description="Approved and rejected contracts will appear here." />
          </app-card>
        } @else {
          <app-card>
            <div class="overflow-x-auto">
              <table class="app-table">
                <thead>
                  <tr>
                    <th>Contract</th>
                    <th>Party</th>
                    <th>Decision</th>
                    <th>Decided by</th>
                    <th>Notes</th>
                    <th>Date</th>
                  </tr>
                </thead>
                <tbody>
                  @for (a of history(); track a.id) {
                    @if (a.approvalStatus !== 'Pending') {
                      <tr>
                        <td>
                          <div class="font-medium text-fg">{{ a.title }}</div>
                          <div class="text-[11px] text-fg-muted">{{ a.contractNumber }}</div>
                        </td>
                        <td class="text-fg-muted">{{ a.partyName }}</td>
                        <td>
                          <app-badge [tone]="a.approvalStatus === 'Approved' ? 'success' : 'danger'">
                            {{ a.approvalStatus }}
                          </app-badge>
                        </td>
                        <td class="text-fg-muted">{{ a.decidedByName ?? '—' }}</td>
                        <td class="text-fg-muted max-w-[200px] truncate">{{ a.notes ?? '—' }}</td>
                        <td class="text-fg-muted">{{ a.decidedAt | date:'mediumDate' }}</td>
                      </tr>
                    }
                  }
                </tbody>
              </table>
            </div>
          </app-card>
        }
      }
    </div>

    <!-- Approve / Reject modal -->
    @if (decideTarget()) {
      <app-modal
        [title]="decideMode() === 'approve' ? 'Approve Contract' : 'Reject Contract'"
        [icon]="decideMode() === 'approve' ? 'check-circle' : 'x-circle'"
        (close)="decideTarget.set(null)"
        maxWidth="480px">
        <div class="space-y-4">
          <!-- Contract summary -->
          <div class="rounded-[5px] border border-border bg-surface-muted px-4 py-3">
            <p class="text-[13px] font-medium text-fg">{{ decideTarget()!.title }}</p>
            <p class="text-[11px] text-fg-muted">{{ decideTarget()!.contractNumber }} · {{ decideTarget()!.partyName }}</p>
          </div>

          <!-- Signature -->
          <div>
            <label class="mb-2 block text-[11px] font-medium text-fg">
              {{ decideMode() === 'approve' ? 'Approval signature' : 'Your signature' }}
              <span class="text-danger">*</span>
            </label>
            <!-- Mode tabs -->
            <div class="mb-3 inline-flex rounded-[5px] border border-border bg-surface-hover p-1">
              <button type="button"
                (click)="sigMode.set('type'); sigImageUrl.set(null)"
                [class]="sigMode() === 'type'
                  ? 'rounded-[3px] bg-primary px-3 py-1 text-[12px] font-medium text-white'
                  : 'rounded-[3px] px-3 py-1 text-[12px] text-fg-muted hover:text-fg'">
                Type
              </button>
              <button type="button"
                (click)="sigMode.set('draw'); sigImageUrl.set(null)"
                [class]="sigMode() === 'draw'
                  ? 'rounded-[3px] bg-primary px-3 py-1 text-[12px] font-medium text-white'
                  : 'rounded-[3px] px-3 py-1 text-[12px] text-fg-muted hover:text-fg'">
                Upload Image
              </button>
            </div>

            @if (sigMode() === 'type') {
              <input type="text" [(ngModel)]="decideName"
                placeholder="Type your full name"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
              @if (decideName.trim()) {
                <p class="mt-2 font-['Georgia',serif] text-[22px] text-primary">{{ decideName }}</p>
              }
            } @else {
              @if (!sigImageUrl()) {
                <label class="flex flex-col items-center justify-center gap-2 rounded-[5px] border-2 border-dashed border-border bg-surface-hover px-4 py-8 cursor-pointer hover:border-primary hover:bg-primary/5 transition-colors">
                  <app-icon name="arrow-up" [size]="8" class="text-fg-muted" />
                  <span class="text-[13px] font-medium text-fg">Click to upload signature image</span>
                  <span class="text-[11px] text-fg-muted">PNG, JPG or SVG</span>
                  <input type="file" accept="image/*" class="sr-only" (change)="onUploadFile($event)" />
                </label>
              } @else if (sigEditing()) {
                <app-signature-editor
                  [src]="sigImageUrl()!"
                  (applied)="onSigApplied($event)"
                  (cancelled)="sigEditing.set(false)" />
                <button type="button" (click)="sigImageUrl.set(null); sigEditing.set(false)"
                  class="mt-1 text-[11px] text-danger hover:underline">Remove image</button>
              } @else {
                <div class="relative">
                  <div class="checker rounded-[5px] border border-border p-3">
                    <img [src]="sigImageUrl()!" class="h-16 max-w-full object-contain" alt="signature" />
                  </div>
                  <div class="mt-1 flex gap-3">
                    <button type="button" (click)="sigEditing.set(true)"
                      class="text-[11px] text-primary hover:underline">Change signature</button>
                    <button type="button" (click)="sigImageUrl.set(null)"
                      class="text-[11px] text-danger hover:underline">Remove</button>
                  </div>
                </div>
              }
            }
          </div>

          <!-- Notes -->
          <div>
            <label class="mb-1 block text-[11px] font-medium text-fg">Notes <span class="text-fg-subtle">(optional)</span></label>
            <textarea [(ngModel)]="decideNotes" rows="2"
              [placeholder]="decideMode() === 'reject' ? 'Reason for rejection…' : 'Comments or conditions…'"
              class="w-full resize-none rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"></textarea>
          </div>
        </div>

        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="decideTarget.set(null)">Cancel</app-button>
          @if (decideMode() === 'approve') {
            <app-button [loading]="acting()" [disabled]="acting() || !canDecide()" (click)="doDecide()">
              <app-icon name="check" [size]="3.5" /> Approve Contract
            </app-button>
          } @else {
            <app-button variant="danger" [loading]="acting()" [disabled]="acting() || !canDecide()" (click)="doDecide()">
              <app-icon name="x" [size]="3.5" /> Reject Contract
            </app-button>
          }
        </div>
      </app-modal>
    }
  `,
})
export class ContractApprovalsComponent implements OnInit {
  private svc = inject(ContractsService);
  private toast = inject(ToastService);
  private route = inject(ActivatedRoute);

  loading = signal(true);
  activeTab = signal('Pending');
  pending = signal<ContractApproval[]>([]);
  history = signal<ContractApproval[]>([]);

  decideTarget = signal<ContractApproval | null>(null);
  decideMode = signal<'approve' | 'reject'>('approve');
  decideName = '';
  decideNotes = '';
  sigMode = signal<'type' | 'draw'>('type');
  sigImageUrl = signal<string | null>(null);
  sigEditing = signal(false);
  acting = signal(false);

  canDecide(): boolean {
    if (this.sigMode() === 'type') return !!this.decideName.trim();
    return !!this.sigImageUrl();
  }

  async ngOnInit() {
    // Read params synchronously before any async work — snapshot is reliable at this point
    const initAction = this.route.snapshot.queryParamMap.get('action') as 'approve' | 'reject' | null;
    const initContractId = this.route.snapshot.queryParamMap.get('contract');

    await this.load();

    // Auto-open modal from notification link
    if ((initAction === 'approve' || initAction === 'reject') && initContractId) {
      const target = this.pending().find(a => a.contractId === initContractId);
      if (target) this.openDecide(target, initAction);
    }

    // Handle re-navigation to this same route with new params (component reused)
    let isFirstEmit = true;
    this.route.queryParamMap.subscribe(params => {
      if (isFirstEmit) { isFirstEmit = false; return; }
      const action = params.get('action') as 'approve' | 'reject' | null;
      const contractId = params.get('contract');
      if ((action === 'approve' || action === 'reject') && contractId) {
        const target = this.pending().find(a => a.contractId === contractId);
        if (target) this.openDecide(target, action);
      }
    });
  }

  async load() {
    this.loading.set(true);
    try {
      const [p, h] = await Promise.all([
        this.svc.getPendingApprovals(),
        this.svc.getApprovalHistory(),
      ]);
      this.pending.set(p);
      this.history.set(h);
    } finally {
      this.loading.set(false);
    }
  }

  openDecide(a: ContractApproval, mode: 'approve' | 'reject') {
    this.decideTarget.set(a);
    this.decideMode.set(mode);
    this.decideName = '';
    this.decideNotes = '';
    this.sigMode.set('type');
    this.sigImageUrl.set(null);
    this.sigEditing.set(false);
  }

  onUploadFile(event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      this.sigImageUrl.set(reader.result as string);
      this.sigEditing.set(true);
    };
    reader.readAsDataURL(file);
  }

  onSigApplied(dataUrl: string) {
    this.sigImageUrl.set(dataUrl);
    this.sigEditing.set(false);
  }

  async doDecide() {
    const target = this.decideTarget();
    if (!target || !this.canDecide()) return;
    this.acting.set(true);

    const isType = this.sigMode() === 'type';
    const sigType = isType ? 'text' : 'image';
    const sigName = isType ? this.decideName.trim() : null;
    const sigData = isType ? null : this.sigImageUrl();
    const decidedByName = isType ? this.decideName.trim() : (this.decideTarget()?.title ?? 'Approver');

    try {
      if (this.decideMode() === 'approve') {
        await this.svc.approveContract(target.contractId, this.decideNotes || null, decidedByName, sigType, sigName, sigData);
        this.toast.success('Contract approved. Awaiting party signature.');
      } else {
        await this.svc.rejectContract(target.contractId, this.decideNotes || null, decidedByName, sigType, sigName, sigData);
        this.toast.info('Contract rejected and returned to Draft.');
      }
      this.decideTarget.set(null);
      await this.load();
    } catch {
      this.toast.error('Action failed. Please try again.');
    } finally {
      this.acting.set(false);
    }
  }
}
