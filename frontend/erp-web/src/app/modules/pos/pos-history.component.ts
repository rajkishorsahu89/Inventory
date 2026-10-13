import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { ComplianceProfileService, OrganisationComplianceProfile } from '../organisation/compliance-profile/compliance-profile.service';
import { OrganisationProfile, OrganisationProfileService } from '../organisation/organisation-profile/organisation-profile.service';
import { PosSaleDetailDto, PosSaleSummaryDto, PosService } from './pos.service';

const PAYMENT_TONES: Record<string, BadgeTone> = {
  Cash: 'success',
  Card: 'primary',
  UPI: 'primary',
  NetBanking: 'neutral',
};

const MONTH_OPTIONS: SelectOption[] = [
  { value: '', label: 'All months' },
  ...['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec']
    .map((m, i) => ({ value: String(i + 1), label: m })),
];

@Component({
  selector: 'app-pos-history',
  standalone: true,
  imports: [
    DatePipe, DecimalPipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SelectComponent,
    SkeletonComponent, TableToolbarComponent,
  ],
  templateUrl: './pos-history.component.html',
})
export class PosHistoryComponent implements OnInit {
  private readonly posService = inject(PosService);
  private readonly toast = inject(ToastService);
  private readonly complianceService = inject(ComplianceProfileService);
  private readonly profileService = inject(OrganisationProfileService);

  orgProfile: OrganisationProfile | null = null;
  orgCompliance: OrganisationComplianceProfile | null = null;

  readonly monthOptions = MONTH_OPTIONS;

  sales = signal<PosSaleSummaryDto[]>([]);
  loading = signal(true);
  search = signal('');

  filterMonthStr = signal('');
  get filterMonth(): string { return this.filterMonthStr(); }
  set filterMonth(v: string) { this.filterMonthStr.set(v); }

  filteredSales = computed(() => {
    const term = this.search().toLowerCase();
    const month = Number(this.filterMonthStr()) || 0;
    return this.sales().filter((s) => {
      if (month && new Date(s.saleDate).getMonth() + 1 !== month) return false;
      if (!term) return true;
      return `${s.receiptNumber} ${s.customerName ?? ''} ${s.paymentMethod}`.toLowerCase().includes(term);
    });
  });

  // Detail modal
  detail = signal<PosSaleDetailDto | null>(null);
  loadingDetail = signal(false);
  showDetail = signal(false);

  // Void confirmation
  voidingId = signal<string | null>(null);
  voidSaving = signal(false);

  async ngOnInit(): Promise<void> {
    const [, profile, compliance] = await Promise.all([
      this.refresh(),
      this.profileService.get().catch(() => null),
      this.complianceService.get().catch(() => null),
    ]);
    this.orgProfile = profile;
    this.orgCompliance = compliance;
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.sales.set(await this.posService.getSales());
    } finally {
      this.loading.set(false);
    }
  }

  async openDetail(sale: PosSaleSummaryDto): Promise<void> {
    this.showDetail.set(true);
    this.loadingDetail.set(true);
    try {
      this.detail.set(await this.posService.getSale(sale.id));
    } finally {
      this.loadingDetail.set(false);
    }
  }

  async voidSale(): Promise<void> {
    const id = this.voidingId();
    if (!id) return;
    this.voidSaving.set(true);
    try {
      await this.posService.voidSale(id);
      this.voidingId.set(null);
      this.showDetail.set(false);
      await this.refresh();
      this.toast.info('Sale voided.');
    } catch {
      this.toast.error('Could not void sale.');
    } finally {
      this.voidSaving.set(false);
    }
  }

  printReceipt(d: PosSaleDetailDto): void {
    const org = this.orgProfile;
    const compliance = this.orgCompliance;
    const orgName = org?.name ?? 'Organisation';

    const orgMeta = [
      compliance?.registeredAddress ? `<div class="org-addr">${compliance.registeredAddress.replace(/\n/g, '<br/>')}</div>` : '',
      compliance?.gstin ? `<div><span class="label">GSTIN:</span> <span class="val">${compliance.gstin}</span></div>` : '',
      compliance?.tan   ? `<div><span class="label">TAN:</span> <span class="val">${compliance.tan}</span></div>` : '',
      compliance?.pan   ? `<div><span class="label">PAN:</span> <span class="val">${compliance.pan}</span></div>` : '',
    ].filter(Boolean).join('');

    const lines = d.lines.map(l => `
      <tr>
        <td>${l.productName}${l.productCode ? `<br/><small>${l.productCode}</small>` : ''}</td>
        <td class="num">${l.quantity}</td>
        <td class="num">₹${l.unitPrice.toFixed(2)}</td>
        <td class="num">${l.discountPct}%</td>
        <td class="num">₹${l.lineTotal.toFixed(2)}</td>
      </tr>`).join('');

    const html = `<!DOCTYPE html><html><head><meta charset="utf-8"/>
<title>Receipt ${d.receiptNumber}</title>
<style>
  body { font-family: Arial, sans-serif; font-size: 12px; margin: 32px; color: #111; max-width: 720px; }
  .org-header { border-bottom: 2px solid #111; padding-bottom: 12px; margin-bottom: 16px; display: flex; justify-content: space-between; align-items: flex-start; gap: 24px; }
  .org-name { font-size: 20px; font-weight: 700; margin: 0 0 4px; }
  .org-addr { color: #555; font-size: 11px; line-height: 1.5; }
  .org-ids { text-align: right; font-size: 11px; }
  .org-ids div { margin-bottom: 2px; }
  .receipt-title { font-size: 14px; font-weight: 600; margin: 0 0 12px; }
  .meta { display: grid; grid-template-columns: repeat(3, 1fr); gap: 12px; margin-bottom: 16px; background: #f8f8f8; padding: 10px 12px; border-radius: 4px; }
  .label { font-size: 10px; color: #666; text-transform: uppercase; letter-spacing: .04em; display: block; }
  .val { font-weight: 600; }
  table { width: 100%; border-collapse: collapse; margin-bottom: 12px; }
  th { font-size: 10px; text-transform: uppercase; color: #666; padding: 5px 6px; border-bottom: 1px solid #ddd; text-align: left; }
  td { padding: 6px 6px; border-bottom: 1px solid #f0f0f0; vertical-align: top; }
  .num { text-align: right; }
  .totals { margin-left: auto; width: 220px; border-collapse: collapse; }
  .totals td { padding: 3px 6px; border: none; }
  .totals td:first-child { color: #666; }
  .totals td:last-child { text-align: right; }
  .total-row td { font-weight: 700; font-size: 14px; border-top: 2px solid #111; padding-top: 6px; }
  .voided { background: #fee2e2; color: #b91c1c; padding: 6px 12px; font-weight: 700; display: inline-block; margin-bottom: 12px; border-radius: 4px; }
  .thanks { text-align: center; color: #666; margin-top: 24px; font-style: italic; border-top: 1px solid #eee; padding-top: 12px; }
  @media print { body { margin: 0; } }
</style></head><body>
<div class="org-header">
  <div>
    <p class="org-name">${orgName}</p>
    ${compliance?.registeredAddress ? `<div class="org-addr">${compliance.registeredAddress.replace(/\n/g, '<br/>')}</div>` : ''}
  </div>
  <div class="org-ids">
    ${compliance?.gstin ? `<div><span class="label">GSTIN</span><span class="val">${compliance.gstin}</span></div>` : ''}
    ${compliance?.tan   ? `<div><span class="label">TAN</span><span class="val">${compliance.tan}</span></div>` : ''}
    ${compliance?.pan   ? `<div><span class="label">PAN</span><span class="val">${compliance.pan}</span></div>` : ''}
  </div>
</div>
<p class="receipt-title">Sale Receipt</p>
<div class="meta">
  <div><span class="label">Receipt #</span><span class="val">${d.receiptNumber}</span></div>
  <div><span class="label">Date</span><span class="val">${new Date(d.saleDate).toLocaleString('en-IN')}</span></div>
  <div><span class="label">Payment</span><span class="val">${d.paymentMethod}</span></div>
  ${d.customerName ? `<div><span class="label">Customer</span><span class="val">${d.customerName}</span></div>` : ''}
  ${d.customerPhone ? `<div><span class="label">Phone</span><span class="val">${d.customerPhone}</span></div>` : ''}
  ${d.customerAddress ? `<div style="grid-column:span 3"><span class="label">Bill To</span><span class="val">${d.customerAddress.replace(/\n/g, ', ')}</span></div>` : ''}
  <div><span class="label">Status</span><span class="val">${d.status}</span></div>
</div>
${d.status === 'Voided' ? '<div class="voided">VOIDED</div>' : ''}
<table>
  <thead><tr>
    <th>Item</th><th class="num">Qty</th><th class="num">Price</th><th class="num">Disc%</th><th class="num">Total</th>
  </tr></thead>
  <tbody>${lines}</tbody>
</table>
<table class="totals">
  <tbody>
    <tr><td>Sub-total</td><td>₹${d.subTotal.toFixed(2)}</td></tr>
    ${d.discountAmount > 0 ? `<tr><td>Discount</td><td style="color:#b91c1c">−₹${d.discountAmount.toFixed(2)}</td></tr>` : ''}
    ${d.taxAmount > 0 ? `<tr><td>Tax</td><td>₹${d.taxAmount.toFixed(2)}</td></tr>` : ''}
    <tr class="total-row"><td>Total</td><td>₹${d.totalAmount.toFixed(2)}</td></tr>
  </tbody>
</table>
${d.notes ? `<p style="font-size:11px;color:#555"><strong>Notes:</strong> ${d.notes}</p>` : ''}
<p class="thanks">Thank you for your purchase!</p>
<script>window.onload = () => window.print();<\/script>
</body></html>`;

    const w = window.open('', '_blank');
    if (w) { w.document.write(html); w.document.close(); }
  }

  paymentTone(method: string): BadgeTone {
    return PAYMENT_TONES[method] ?? 'neutral';
  }

  statusTone(status: string): BadgeTone {
    return status === 'Completed' ? 'success' : 'danger';
  }

  monthFilterOptions(): SelectOption[] {
    return MONTH_OPTIONS;
  }
}
