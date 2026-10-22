import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PurchasingService, RequisitionDto, CreateRequisitionRequest, CreateRequisitionLineRequest } from './purchasing.service';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InputComponent } from '../../shared/components/input.component';
import type { BadgeTone } from '../../shared/components/badge.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-purchasing-requisitions',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, CurrencyPipe, StatCardComponent, TableToolbarComponent, BadgeComponent, ButtonComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, InputComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-requisitions.component.html',
})
export class PurchasingRequisitionsComponent implements OnInit {
  private readonly svc = inject(PurchasingService);

  requisitions = signal<RequisitionDto[]>([]);
  loading = signal(true);
  search = signal('');
  showModal = signal(false);
  showDetail = signal(false);
  selected = signal<RequisitionDto | null>(null);
  saving = signal(false);
  actingId = signal<string | null>(null);
  error = signal<string | null>(null);
  rejectId = signal<string | null>(null);
  rejectReason = signal('');

  form = { requestedBy: '', department: '', notes: '' };
  lines: { productName: string; qty: number; estimatedUnitPrice: number; notes: string }[] = [];

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.requisitions().filter(r =>
      r.reqNumber.toLowerCase().includes(q) ||
      r.requestedBy.toLowerCase().includes(q) ||
      r.department.toLowerCase().includes(q));
  });

  draftCount = computed(() => this.requisitions().filter(r => r.status === 'Draft').length);
  submittedCount = computed(() => this.requisitions().filter(r => r.status === 'Submitted').length);
  approvedCount = computed(() => this.requisitions().filter(r => r.status === 'Approved').length);
  totalEstimated = computed(() => this.requisitions().reduce((s, r) => s + r.totalEstimated, 0));

  async ngOnInit() { await this.load(); this.loading.set(false); }
  private async load() { this.requisitions.set(await this.svc.getRequisitions()); }

  openModal() {
    this.form = { requestedBy: '', department: '', notes: '' };
    this.lines = [{ productName: '', qty: 1, estimatedUnitPrice: 0, notes: '' }];
    this.error.set(null);
    this.showModal.set(true);
  }

  addLine() { this.lines.push({ productName: '', qty: 1, estimatedUnitPrice: 0, notes: '' }); }
  removeLine(i: number) { if (this.lines.length > 1) this.lines.splice(i, 1); }

  async save() {
    if (!this.form.requestedBy || !this.form.department || this.lines.some(l => !l.productName || l.qty <= 0)) {
      this.error.set('Requested by, department, and at least one valid line are required.');
      return;
    }
    this.saving.set(true);
    try {
      const r: CreateRequisitionRequest = { requestedBy: this.form.requestedBy, department: this.form.department, notes: this.form.notes || null, lines: this.lines.map(l => ({ productId: null, productName: l.productName, qty: l.qty, estimatedUnitPrice: l.estimatedUnitPrice, notes: l.notes || null } as CreateRequisitionLineRequest)) };
      await this.svc.createRequisition(r);
      await this.load();
      this.showModal.set(false);
    } catch { this.error.set('Failed to create requisition.'); }
    finally { this.saving.set(false); }
  }

  viewDetail(req: RequisitionDto) { this.selected.set(req); this.showDetail.set(true); }

  async submit(id: string) { this.actingId.set(id); try { await this.svc.submitRequisition(id); await this.load(); this.refreshSelected(id); } finally { this.actingId.set(null); } }
  async approve(id: string) { this.actingId.set(id); try { await this.svc.approveRequisition(id); await this.load(); this.refreshSelected(id); } finally { this.actingId.set(null); } }
  async convert(id: string) { this.actingId.set(id); try { await this.svc.convertRequisitionToPo(id); await this.load(); this.refreshSelected(id); } finally { this.actingId.set(null); } }

  startReject(id: string) { this.rejectId.set(id); this.rejectReason.set(''); }
  async confirmReject() {
    const id = this.rejectId();
    if (!id || !this.rejectReason()) return;
    this.actingId.set(id);
    try { await this.svc.rejectRequisition(id, this.rejectReason()); await this.load(); this.rejectId.set(null); this.refreshSelected(id); }
    finally { this.actingId.set(null); }
  }

  private refreshSelected(id: string) { if (this.selected()?.id === id) this.selected.set(this.requisitions().find(r => r.id === id) ?? null); }

  tone(status: string): BadgeTone {
    const map: Record<string, BadgeTone> = { Draft: 'neutral', Submitted: 'primary', Approved: 'success', Rejected: 'danger', Converted: 'warning' };
    return map[status] ?? 'neutral';
  }
}
