import { Component, OnInit, OnDestroy, inject, signal } from '@angular/core';
import { Router, NavigationEnd } from '@angular/router';
import { filter, Subscription } from 'rxjs';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { ToastService } from '../../core/toast/toast.service';
import { InventoryService, StockAdjustmentBatch } from './inventory.service';
import { AiReportService } from '../../core/ai-report/ai-report.service';
import { AuthService } from '../../core/auth/auth.service';
import { UsersService, OrgUser } from '../organisation/users/users.service';

@Component({
  selector: 'app-inventory-adj-approvals',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, BadgeComponent,
    SkeletonComponent, IconComponent, CardComponent, EmptyStateComponent, InputComponent, ModalComponent],
  templateUrl: './inventory-adj-approvals.component.html',
})
export class InventoryAdjApprovalsComponent implements OnInit, OnDestroy {
  private readonly inventoryService = inject(InventoryService);
  private readonly aiService = inject(AiReportService);
  private readonly toast = inject(ToastService);
  private readonly auth = inject(AuthService);
  private readonly usersService = inject(UsersService);
  private readonly router = inject(Router);
  private subs = new Subscription();
  private onVisible = () => { if (document.visibilityState === 'visible') this.load(); };

  batches = signal<StockAdjustmentBatch[]>([]);
  loading = signal(true);
  processing = signal<string | null>(null);
  expandedId = signal<string | null>(null);

  // Approve confirm modal
  confirmBatch = signal<StockAdjustmentBatch | null>(null);

  // Reject modal
  rejectBatch = signal<StockAdjustmentBatch | null>(null);
  rejectReason = '';

  // AI recommendation (per batch id)
  aiLoading = signal<string | null>(null);
  aiResults = signal<Record<string, { headline: string; body: string }>>({});

  // Reassign approvers
  users = signal<OrgUser[]>([]);
  reassignBatch = signal<StockAdjustmentBatch | null>(null);
  reassignSelectedIds = signal<Set<string>>(new Set());
  reassignSearch = '';
  reassigning = signal(false);

  get filteredReassignUsers(): OrgUser[] {
    const q = this.reassignSearch.toLowerCase();
    return this.users().filter(u => u.isActive &&
      (!q || `${u.firstName} ${u.lastName}`.toLowerCase().includes(q) || u.email.toLowerCase().includes(q)));
  }

  get selectedReassignUsers(): OrgUser[] {
    return this.users().filter(u => this.reassignSelectedIds().has(u.id));
  }

  initials(u: OrgUser) { return `${u.firstName[0] ?? ''}${u.lastName[0] ?? ''}`.toUpperCase(); }
  avatarColor(u: OrgUser): string {
    const colors = ['bg-violet-500','bg-blue-500','bg-green-500','bg-orange-500','bg-pink-500','bg-teal-500'];
    return colors[(u.firstName.charCodeAt(0) + u.lastName.charCodeAt(0)) % colors.length];
  }

  isReassignSelected(id: string) { return this.reassignSelectedIds().has(id); }
  toggleReassign(id: string) {
    const s = new Set(this.reassignSelectedIds());
    s.has(id) ? s.delete(id) : s.add(id);
    this.reassignSelectedIds.set(s);
  }

  openReassign(batch: StockAdjustmentBatch) {
    // Pre-select current approvers by matching emails
    const pre = new Set<string>();
    for (const a of batch.designatedApprovers ?? []) {
      const m = a.match(/<(.+?)>/);
      const email = m ? m[1] : a;
      const u = this.users().find(x => x.email.toLowerCase() === email.toLowerCase());
      if (u) pre.add(u.id);
    }
    this.reassignSelectedIds.set(pre);
    this.reassignSearch = '';
    this.reassignBatch.set(batch);
  }

  closeReassign() { this.reassignBatch.set(null); }

  async confirmReassign() {
    const batch = this.reassignBatch();
    if (!batch) return;
    this.reassigning.set(true);
    try {
      const approvers = this.selectedReassignUsers.map(u => `${u.firstName} ${u.lastName} <${u.email}>`);
      const result = await this.inventoryService.reassignApprovers(batch.id, approvers);
      this.batches.update(list => list.map(b => b.id === batch.id
        ? { ...b, designatedApprovers: result.approvers } : b));
      this.toast.success('Approvers updated.');
      this.closeReassign();
    } catch {
      this.toast.error('Failed to reassign approvers.');
    } finally { this.reassigning.set(false); }
  }

  async ngOnInit() {
    const [, users] = await Promise.all([this.load(), this.usersService.getUsers()]);
    this.users.set(users);

    // Reload when navigating back to this page (e.g. from a notification link)
    this.subs.add(
      this.router.events.pipe(
        filter(e => e instanceof NavigationEnd && e.urlAfterRedirects.includes('adj-approvals'))
      ).subscribe(() => this.load())
    );

    // Reload when the browser tab regains focus (notification panel closed, window switched back)
    document.addEventListener('visibilitychange', this.onVisible);
  }

  ngOnDestroy() {
    this.subs.unsubscribe();
    document.removeEventListener('visibilitychange', this.onVisible);
  }

  async load() {
    this.loading.set(true);
    try { this.batches.set(await this.inventoryService.getAdjustmentBatches()); }
    finally { this.loading.set(false); }
  }

  toggle(id: string) {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }

  // ── Approve flow ──────────────────────────────────────────────────────────

  startApprove(batch: StockAdjustmentBatch) { this.confirmBatch.set(batch); }
  cancelApprove() { this.confirmBatch.set(null); }

  async confirmApprove() {
    const batch = this.confirmBatch();
    if (!batch) return;
    this.processing.set(batch.id);
    try {
      await this.inventoryService.approveAdjustmentBatch(batch.id);
      this.toast.success('Batch approved — stock updated.');
      this.confirmBatch.set(null);
      await this.load();
    } catch {
      this.toast.error('Failed to approve batch.');
    } finally {
      this.processing.set(null);
    }
  }

  // ── Reject flow ───────────────────────────────────────────────────────────

  startReject(batch: StockAdjustmentBatch) {
    this.rejectBatch.set(batch);
    this.rejectReason = '';
  }

  cancelReject() {
    this.rejectBatch.set(null);
    this.rejectReason = '';
  }

  async confirmReject() {
    const batch = this.rejectBatch();
    if (!batch) return;
    if (!this.rejectReason.trim()) {
      this.toast.error('Enter a rejection reason.');
      return;
    }
    this.processing.set(batch.id);
    try {
      await this.inventoryService.rejectAdjustmentBatch(batch.id, this.rejectReason.trim());
      this.toast.success('Batch rejected.');
      this.rejectBatch.set(null);
      await this.load();
    } catch {
      this.toast.error('Failed to reject batch.');
    } finally {
      this.processing.set(null);
    }
  }

  // ── Ask AI ────────────────────────────────────────────────────────────────

  async askAi(batch: StockAdjustmentBatch) {
    this.aiLoading.set(batch.id);
    try {
      const context = {
        batchRef: batch.batchRef,
        submittedBy: batch.submittedBy,
        submittedAt: batch.submittedAt,
        lines: batch.lines.map(l => ({
          product: l.productName,
          type: l.movementType,
          qty: l.quantity,
          note: l.note,
        })),
      };
      const result = await this.aiService.summarizeSection({
        moduleId: 'inventory',
        sectionId: `adj-batch-${batch.id}`,
        prompt: `Review this stock adjustment batch and recommend whether to Approve or Reject it. Consider unusual quantities, missing notes, suspicious movement types, and overall legitimacy. Give a clear APPROVE or REJECT recommendation with a one-line reasoning.`,
        context,
      });
      this.aiResults.update(r => ({ ...r, [batch.id]: result }));
    } catch {
      this.toast.error('AI recommendation failed.');
    } finally {
      this.aiLoading.set(null);
    }
  }

  aiResult(id: string) { return this.aiResults()[id] ?? null; }

  // ── Helpers ───────────────────────────────────────────────────────────────

  canReview(batch: StockAdjustmentBatch): boolean {
    const approvers = batch.designatedApprovers;
    if (!approvers?.length) return true; // no specific approvers → anyone can review
    const myEmail = (this.auth.email() ?? '').toLowerCase();
    return approvers.some(a => a.toLowerCase().includes(myEmail));
  }

  statusTone(status: string): BadgeTone {
    if (status === 'Approved') return 'success';
    if (status === 'Rejected') return 'danger';
    return 'warning';
  }

  movementTone(type: string): BadgeTone {
    if (type === 'In') return 'success';
    if (type === 'Out') return 'danger';
    return 'neutral';
  }

  formatDate(d: string): string {
    return new Date(d).toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' });
  }
}
