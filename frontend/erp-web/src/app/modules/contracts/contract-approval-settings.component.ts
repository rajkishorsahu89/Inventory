import { Component, ElementRef, OnInit, ViewChild, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ContractsService } from './contracts.service';
import { UsersService, OrgUser } from '../organisation/users/users.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';

@Component({
  selector: 'app-contract-approval-settings',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule,
    PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, IconComponent],
  template: `
    <div class="space-y-6">
      <app-page-header
        title="Approval Settings"
        subtitle="Configure who must approve contracts before they become active">
        <app-button variant="secondary" routerLink="/contracts/approvals">
          <app-icon name="arrow-left" [size]="3.5" /> Approvals
        </app-button>
      </app-page-header>

      @if (loading()) {
        <app-card><app-skeleton [rows]="6" /></app-card>
      } @else {

        <!-- ── Enable toggle ─────────────────────────────────────────── -->
        <app-card>
          <div class="flex items-start justify-between gap-6 p-2">
            <div>
              <p class="text-[14px] font-semibold text-fg">Enable approval workflow</p>
              <p class="mt-1 max-w-prose text-[12px] text-fg-muted">
                When on, Draft contracts must be submitted and approved before they become Active.
                Approvers receive an in-app notification when a contract is waiting for them.
              </p>
            </div>
            <!-- Toggle -->
            <button type="button" (click)="isEnabled = !isEnabled" role="switch" [attr.aria-checked]="isEnabled"
              [class]="isEnabled
                ? 'relative mt-0.5 inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full bg-primary transition-colors focus:outline-none focus:ring-2 focus:ring-primary/30'
                : 'relative mt-0.5 inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full bg-border transition-colors focus:outline-none focus:ring-2 focus:ring-primary/30'">
              <span [class]="isEnabled
                ? 'mt-0.5 ml-0.5 inline-block h-5 w-5 translate-x-5 rounded-full bg-white shadow transition-transform'
                : 'mt-0.5 ml-0.5 inline-block h-5 w-5 translate-x-0 rounded-full bg-white shadow transition-transform'">
              </span>
            </button>
          </div>
        </app-card>

        @if (isEnabled) {

          <!-- ── Threshold ──────────────────────────────────────────── -->
          <app-card>
            <div class="p-2">
              <p class="mb-3 text-[13px] font-semibold text-fg">When to require approval</p>
              <div class="space-y-2.5">
                <label class="flex cursor-pointer items-start gap-3 rounded-[5px] border p-3 transition-colors
                  {{ thresholdMode === 'all' ? 'border-primary bg-primary-bg' : 'border-border bg-surface-hover hover:border-border-strong' }}">
                  <input type="radio" [(ngModel)]="thresholdMode" value="all" class="mt-0.5 accent-primary shrink-0" />
                  <div>
                    <p class="text-[13px] font-medium text-fg">All contracts</p>
                    <p class="text-[11px] text-fg-muted">Every contract requires approval before going active.</p>
                  </div>
                </label>
                <label class="flex cursor-pointer items-start gap-3 rounded-[5px] border p-3 transition-colors
                  {{ thresholdMode === 'above' ? 'border-primary bg-primary-bg' : 'border-border bg-surface-hover hover:border-border-strong' }}">
                  <input type="radio" [(ngModel)]="thresholdMode" value="above" class="mt-0.5 accent-primary shrink-0" />
                  <div class="flex-1">
                    <p class="text-[13px] font-medium text-fg">Above a value threshold</p>
                    <p class="text-[11px] text-fg-muted">Only contracts whose value exceeds the limit need approval.</p>
                    @if (thresholdMode === 'above') {
                      <div class="mt-2 flex items-center gap-2">
                        <span class="text-[12px] text-fg-muted">Require approval when value exceeds</span>
                        <input type="number" [(ngModel)]="thresholdValue" min="0"
                          class="w-28 rounded-[5px] border border-border bg-surface px-2.5 py-1 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
                      </div>
                    }
                  </div>
                </label>
              </div>
            </div>
          </app-card>

          <!-- ── Approval chain ─────────────────────────────────────── -->
          <app-card>
            <div class="p-2">
              <div class="mb-1">
                <p class="text-[13px] font-semibold text-fg">Approval chain</p>
                <p class="mt-0.5 text-[11px] text-fg-muted">
                  Approvers are notified in order. Add people from your organisation — they must have an account.
                </p>
              </div>

              <!-- User picker -->
              <div class="relative mt-3" #pickerWrapper>
                <div class="flex items-center gap-2 rounded-[5px] border border-border bg-surface-hover px-3 py-2
                  focus-within:border-primary focus-within:ring-4 focus-within:ring-primary/10">
                  <app-icon name="search" [size]="3.5" class="shrink-0 text-fg-subtle" />
                  <input #searchInput type="text"
                    [(ngModel)]="pickerQuery"
                    (input)="onPickerInput()"
                    (focus)="pickerOpen.set(true)"
                    (blur)="onPickerBlur()"
                    (keydown)="onPickerKey($event)"
                    placeholder="Search by name or email to add an approver…"
                    class="flex-1 bg-transparent text-[13px] text-fg placeholder:text-fg-subtle outline-none" />
                </div>

                @if (pickerOpen() && pickerResults().length > 0) {
                  <div class="absolute z-50 mt-1 w-full overflow-hidden rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)]">
                    <div class="max-h-52 overflow-y-auto py-1">
                      @for (u of pickerResults(); track u.id; let i = $index) {
                        <button type="button"
                          (mousedown)="$event.preventDefault()"
                          (click)="addApprover(u)"
                          [class]="'flex w-full items-center gap-3 px-3 py-2.5 text-left transition-colors ' +
                            (pickerHighlight() === i ? 'bg-surface-hover' : 'hover:bg-surface-hover')">
                          <span class="flex size-7 shrink-0 items-center justify-center rounded-full bg-primary/10 text-[11px] font-bold text-primary">
                            {{ initials(u) }}
                          </span>
                          <div class="min-w-0 flex-1">
                            <p class="truncate text-[13px] font-medium text-fg">{{ u.firstName }} {{ u.lastName }}</p>
                            <p class="truncate text-[11px] text-fg-muted">{{ u.email }}</p>
                          </div>
                          <span class="shrink-0 rounded-[3px] bg-surface-muted px-1.5 py-0.5 text-[10px] text-fg-muted">{{ u.roleName }}</span>
                        </button>
                      }
                    </div>
                  </div>
                }

                @if (pickerOpen() && pickerQuery.trim() && pickerResults().length === 0) {
                  <div class="absolute z-50 mt-1 w-full rounded-[5px] border border-border bg-surface px-4 py-3 shadow-[var(--shadow-card)]">
                    <p class="text-[12px] text-fg-muted">No users found for "{{ pickerQuery }}"</p>
                  </div>
                }
              </div>

              <!-- Chain list -->
              @if (chain.length === 0) {
                <div class="mt-3 rounded-[5px] border border-dashed border-border bg-surface-muted px-4 py-6 text-center">
                  <app-icon name="users" [size]="8" class="mx-auto mb-2 text-fg-subtle" />
                  <p class="text-[12px] text-fg-muted">No approvers yet. Search above to add people to the chain.</p>
                </div>
              } @else {
                <div class="mt-3 space-y-2">
                  @for (step of chain; track step.approverEmail; let i = $index) {
                    <div class="flex items-center gap-3 rounded-[5px] border border-border bg-surface px-3 py-2.5">
                      <!-- Order badge -->
                      <span class="flex size-6 shrink-0 items-center justify-center rounded-full bg-primary text-[11px] font-bold text-white">
                        {{ i + 1 }}
                      </span>
                      <!-- Avatar -->
                      <span class="flex size-8 shrink-0 items-center justify-center rounded-full bg-primary/10 text-[12px] font-bold text-primary">
                        {{ nameInitials(step.approverName) }}
                      </span>
                      <!-- Info -->
                      <div class="min-w-0 flex-1">
                        <p class="truncate text-[13px] font-medium text-fg">{{ step.approverName }}</p>
                        <p class="truncate text-[11px] text-fg-muted">{{ step.approverEmail }}</p>
                      </div>
                      <!-- Reorder + Remove -->
                      <div class="flex shrink-0 items-center gap-0.5">
                        <button type="button" (click)="moveUp(i)" [disabled]="i === 0"
                          class="rounded-[5px] p-1 text-fg-muted hover:bg-surface-hover hover:text-fg disabled:opacity-25" title="Move up">
                          <app-icon name="chevron-up" [size]="3.5" />
                        </button>
                        <button type="button" (click)="moveDown(i)" [disabled]="i === chain.length - 1"
                          class="rounded-[5px] p-1 text-fg-muted hover:bg-surface-hover hover:text-fg disabled:opacity-25" title="Move down">
                          <app-icon name="chevron-down" [size]="3.5" />
                        </button>
                        <button type="button" (click)="removeStep(i)"
                          class="ml-1 rounded-[5px] p-1 text-fg-muted hover:bg-danger-bg hover:text-danger" title="Remove">
                          <app-icon name="x" [size]="3.5" />
                        </button>
                      </div>
                    </div>
                  }
                </div>
                <p class="mt-2 text-[11px] text-fg-muted">
                  Approvers are notified in the order shown. Use the arrows to reorder.
                </p>
              }
            </div>
          </app-card>
        }

        <!-- ── Save ──────────────────────────────────────────────────── -->
        <div class="flex justify-end pb-2">
          <app-button [loading]="saving()" [disabled]="saving() || (isEnabled && chain.length === 0)" (click)="save()">
            <app-icon name="check" [size]="3.5" /> Save Settings
          </app-button>
        </div>
      }
    </div>
  `,
})
export class ContractApprovalSettingsComponent implements OnInit {
  private svc = inject(ContractsService);
  private usersSvc = inject(UsersService);
  private toast = inject(ToastService);

  @ViewChild('searchInput') searchInput!: ElementRef<HTMLInputElement>;

  loading = signal(true);
  saving = signal(false);

  isEnabled = false;
  thresholdMode: 'all' | 'above' = 'all';
  thresholdValue = 0;
  chain: { approverName: string; approverEmail: string; order: number }[] = [];

  allUsers = signal<OrgUser[]>([]);
  pickerQuery = '';
  pickerOpen = signal(false);
  pickerHighlight = signal(0);

  readonly pickerResults = computed(() => {
    const q = this.pickerQuery.trim().toLowerCase();
    const existingEmails = new Set(this.chain.map(s => s.approverEmail.toLowerCase()));
    const users = this.allUsers().filter(u =>
      !existingEmails.has(u.email.toLowerCase()) &&
      (!q || u.firstName.toLowerCase().includes(q) || u.lastName.toLowerCase().includes(q) || u.email.toLowerCase().includes(q))
    );
    return users.slice(0, 8);
  });

  async ngOnInit() {
    try {
      const [policy, users] = await Promise.all([
        this.svc.getApprovalPolicy(),
        this.usersSvc.getUsers().catch(() => [] as OrgUser[]),
      ]);
      this.isEnabled = policy.isEnabled;
      this.thresholdMode = policy.requireAboveValue != null ? 'above' : 'all';
      this.thresholdValue = policy.requireAboveValue ?? 0;
      this.chain = policy.steps.map(s => ({ approverName: s.approverName, approverEmail: s.approverEmail, order: s.order }));
      this.allUsers.set(users);
    } finally {
      this.loading.set(false);
    }
  }

  onPickerInput() {
    this.pickerOpen.set(true);
    this.pickerHighlight.set(0);
  }

  onPickerBlur() {
    setTimeout(() => this.pickerOpen.set(false), 150);
  }

  onPickerKey(e: KeyboardEvent) {
    const results = this.pickerResults();
    if (e.key === 'ArrowDown') {
      e.preventDefault();
      this.pickerHighlight.set(Math.min(this.pickerHighlight() + 1, results.length - 1));
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      this.pickerHighlight.set(Math.max(this.pickerHighlight() - 1, 0));
    } else if (e.key === 'Enter' && results[this.pickerHighlight()]) {
      e.preventDefault();
      this.addApprover(results[this.pickerHighlight()]);
    } else if (e.key === 'Escape') {
      this.pickerOpen.set(false);
    }
  }

  addApprover(u: OrgUser) {
    this.chain.push({ approverName: `${u.firstName} ${u.lastName}`, approverEmail: u.email, order: this.chain.length + 1 });
    this.pickerQuery = '';
    this.pickerOpen.set(false);
    this.pickerHighlight.set(0);
  }

  removeStep(i: number) { this.chain.splice(i, 1); }

  moveUp(i: number) {
    if (i === 0) return;
    [this.chain[i - 1], this.chain[i]] = [this.chain[i], this.chain[i - 1]];
  }

  moveDown(i: number) {
    if (i === this.chain.length - 1) return;
    [this.chain[i + 1], this.chain[i]] = [this.chain[i], this.chain[i + 1]];
  }

  initials(u: OrgUser) {
    return `${u.firstName[0] ?? ''}${u.lastName[0] ?? ''}`.toUpperCase();
  }

  nameInitials(name: string) {
    const parts = name.trim().split(' ');
    return parts.length >= 2
      ? `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase()
      : (name[0] ?? '').toUpperCase();
  }

  async save() {
    this.saving.set(true);
    try {
      await this.svc.saveApprovalPolicy({
        isEnabled: this.isEnabled,
        requireAboveValue: this.isEnabled && this.thresholdMode === 'above' ? this.thresholdValue : null,
        steps: this.chain.map((s, i) => ({ ...s, order: i + 1 })),
      });
      this.toast.success('Approval settings saved.');
    } catch {
      this.toast.error('Failed to save settings.');
    } finally {
      this.saving.set(false);
    }
  }
}
