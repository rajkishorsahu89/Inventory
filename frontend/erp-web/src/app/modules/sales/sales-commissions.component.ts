import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DecimalPipe, DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { SalesService, SalesCommission } from './sales.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-sales-commissions',
  standalone: true,
  imports: [FormsModule, DecimalPipe, DatePipe, PageHeaderComponent, StatCardComponent,
    TableToolbarComponent, ButtonComponent, InputComponent,
    BadgeComponent, SkeletonComponent, ModalComponent, OrgCurrencyPipe],
  templateUrl: './sales-commissions.component.html',
})
export class SalesCommissionsComponent implements OnInit {
  private readonly service = inject(SalesService);
  readonly orgCurrency = inject(OrgCurrencyService);

  commissions = signal<SalesCommission[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');

  confirmApprove = signal<SalesCommission | null>(null);
  confirmPay = signal<SalesCommission | null>(null);

  form = { salesPerson: '', periodFrom: '', periodTo: '', totalSales: 0, commissionRate: 0, notes: '' };

  previewAmount = computed(() => {
    const s = Number(this.form.totalSales);
    const r = Number(this.form.commissionRate);
    if (!s || !r) return 0;
    return Math.round(s * r / 100 * 100) / 100;
  });

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.commissions().filter(c =>
      !q || c.salesPerson.toLowerCase().includes(q) || c.status.toLowerCase().includes(q)
    );
  });

  draftCount = computed(() => this.commissions().filter(c => c.status === 'Draft').length);
  approvedCount = computed(() => this.commissions().filter(c => c.status === 'Approved').length);
  totalPaid = computed(() => this.commissions().filter(c => c.status === 'Paid').reduce((s, c) => s + c.commissionAmount, 0));

  async ngOnInit() {
    this.loading.set(true);
    try { this.commissions.set(await this.service.getCommissions()); }
    finally { this.loading.set(false); }
  }

  openModal() {
    this.form = { salesPerson: '', periodFrom: '', periodTo: '', totalSales: 0, commissionRate: 0, notes: '' };
    this.modalError.set('');
    this.showModal.set(true);
  }

  async save() {
    if (!this.form.salesPerson || !this.form.periodFrom || !this.form.periodTo) {
      this.modalError.set('Sales person and period dates are required.');
      return;
    }
    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.createCommission({
        salesPerson: this.form.salesPerson,
        periodFrom: this.form.periodFrom,
        periodTo: this.form.periodTo,
        totalSales: Number(this.form.totalSales),
        commissionRate: Number(this.form.commissionRate),
        notes: this.form.notes || null,
      });
      this.commissions.set(await this.service.getCommissions());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create commission.'); }
    finally { this.saving.set(false); }
  }

  openApproveConfirm(c: SalesCommission) {
    this.confirmApprove.set(c);
  }

  async confirmAndApprove() {
    const c = this.confirmApprove();
    if (!c) return;
    this.confirmApprove.set(null);
    this.actingId.set(c.id);
    try {
      await this.service.approveCommission(c.id);
      this.commissions.set(await this.service.getCommissions());
    } finally { this.actingId.set(null); }
  }

  openPayConfirm(c: SalesCommission) {
    this.confirmPay.set(c);
  }

  async confirmAndPay() {
    const c = this.confirmPay();
    if (!c) return;
    this.confirmPay.set(null);
    this.actingId.set(c.id);
    try {
      await this.service.payCommission(c.id);
      this.commissions.set(await this.service.getCommissions());
    } finally { this.actingId.set(null); }
  }

  statusTone(s: string): BadgeTone {
    if (s === 'Paid') return 'success';
    if (s === 'Approved') return 'primary';
    return 'neutral';
  }
}
