import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { ComplianceProfileService, OrganisationComplianceProfile } from '../organisation/compliance-profile/compliance-profile.service';
import { OrganisationProfile, OrganisationProfileService } from '../organisation/organisation-profile/organisation-profile.service';
import { PosSaleDetailDto, PosSaleLineDto, PosSaleSummaryDto, PosService } from './pos.service';

const PAYMENT_TONES: Record<string, BadgeTone> = {
  Cash: 'success', Card: 'primary', UPI: 'primary', NetBanking: 'neutral',
};

const MONTH_OPTIONS: SelectOption[] = [
  { value: '', label: 'All months' },
  ...['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec']
    .map((m, i) => ({ value: String(i + 1), label: m })),
];

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-pos-history',
  standalone: true,
  imports: [
    DatePipe, DecimalPipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, ModalComponent, PageHeaderComponent, PaginationComponent, SelectComponent,
    SkeletonComponent, StatCardComponent, TableToolbarComponent, OrgCurrencyPipe],
  templateUrl: './pos-history.component.html',
})
export class PosHistoryComponent implements OnInit {
  private readonly posService = inject(PosService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);
  private readonly complianceService = inject(ComplianceProfileService);
  private readonly profileService = inject(OrganisationProfileService);

  orgProfile: OrganisationProfile | null = null;
  orgCompliance: OrganisationComplianceProfile | null = null;

  readonly monthOptions = MONTH_OPTIONS;

  sales = signal<PosSaleSummaryDto[]>([]);
  loading = signal(true);
  private readonly _search = signal('');
  get search(): string { return this._search(); }
  set search(v: string) { this._search.set(v); this.currentPage.set(1); }

  filterMonthStr = signal('');
  get filterMonth(): string { return this.filterMonthStr(); }
  set filterMonth(v: string) { this.filterMonthStr.set(v); this.currentPage.set(1); }

  filteredSales = computed(() => {
    const term = this._search().toLowerCase();
    const month = Number(this.filterMonthStr()) || 0;
    return this.sales().filter((s) => {
      if (month && new Date(s.saleDate).getMonth() + 1 !== month) return false;
      if (!term) return true;
      return `${s.receiptNumber} ${s.customerName ?? ''} ${s.paymentMethod} ${s.status}`.toLowerCase().includes(term);
    });
  });

  readonly totalRevenue = computed(() => this.filteredSales().reduce((s, r) => s + r.totalAmount, 0));
  readonly completedCount = computed(() => this.filteredSales().filter(s => s.status === 'Completed').length);
  readonly returnCount = computed(() => this.filteredSales().filter(s => s.status === 'Return').length);

  readonly pageSize = 20;
  currentPage = signal(1);
  readonly pagedSales = computed(() => {
    const start = (this.currentPage() - 1) * this.pageSize;
    return this.filteredSales().slice(start, start + this.pageSize);
  });

  // Detail modal
  detail = signal<PosSaleDetailDto | null>(null);
  loadingDetail = signal(false);
  showDetail = signal(false);

  // Void confirmation
  voidingId = signal<string | null>(null);
  voidSaving = signal(false);

  // Return flow
  returnMode = signal(false);
  returnQtys = signal<Record<string, number>>({});
  returnReason = '';
  returnSaving = signal(false);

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
    try { this.sales.set(await this.posService.getSales()); }
    finally { this.loading.set(false); }
  }

  async openDetail(sale: PosSaleSummaryDto): Promise<void> {
    this.showDetail.set(true);
    this.returnMode.set(false);
    this.voidingId.set(null);
    this.loadingDetail.set(true);
    try { this.detail.set(await this.posService.getSale(sale.id)); }
    finally { this.loadingDetail.set(false); }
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
      this.voidSaving.set(false); }
  }

  startReturn(): void {
    const d = this.detail();
    if (!d) return;
    const qtys: Record<string, number> = {};
    d.lines.forEach(l => qtys[l.id] = l.quantity);
    this.returnQtys.set(qtys);
    this.returnReason = '';
    this.returnMode.set(true);
  }

  cancelReturn(): void {
    this.returnMode.set(false);
  }

  getReturnQty(lineId: string): number { return this.returnQtys()[lineId] ?? 0; }

  setReturnQty(lineId: string, val: number, maxQty: number): void {
    const n = Math.min(maxQty, Math.max(0, Math.round(Number(val) || 0)));
    this.returnQtys.update(q => ({ ...q, [lineId]: n }));
  }

  returnTotal(): number {
    const d = this.detail();
    if (!d) return 0;
    const qtys = this.returnQtys();
    return d.lines.reduce((sum, l) => sum + (qtys[l.id] ?? 0) * l.unitPrice * (1 - l.discountPct / 100), 0);
  }

  async processReturn(): Promise<void> {
    const d = this.detail();
    if (!d) return;
    const qtys = this.returnQtys();
    const lines = d.lines
      .filter(l => (qtys[l.id] ?? 0) > 0)
      .map(l => ({ saleLineId: l.id, returnQty: qtys[l.id] }));
    if (lines.length === 0) { this.toast.error('Select at least one item to return.'); return; }
    this.returnSaving.set(true);
    try {
      await this.posService.returnSale(d.id, { lines, reason: this.returnReason.trim() });
      this.returnMode.set(false);
      this.showDetail.set(false);
      await this.refresh();
      this.toast.success('Return processed.');
    } catch {
      this.toast.error('Could not process return.');
    } finally {
      this.returnSaving.set(false);
    }
  }

  printReceipt(d: PosSaleDetailDto): void {
    const compliance = this.orgCompliance;
    // Escape HTML to prevent XSS in the print window (data comes from DB)
    const esc = (s: string | null | undefined) =>
      (s ?? '').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;').replace(/'/g,'&#39;');
    const orgName = esc(this.orgProfile?.name ?? 'Organisation');
    const sym = this.orgCurrency.symbol();
    const isReturn = d.status === 'Return';
    const receiptTitle = isReturn ? 'CREDIT NOTE' : (compliance?.gstin ? 'TAX INVOICE' : 'SALE RECEIPT');

    // Item rows
    const itemRows = d.lines.map(l => {
      const total = l.lineTotal.toFixed(2);
      const price = l.unitPrice.toFixed(2);
      const discAmt = (l.unitPrice * l.quantity * l.discountPct / 100).toFixed(2);
      const skuRow = l.productCode ? `<tr><td class="item-sub" colspan="2" style="color:#888;font-size:9.5px">&nbsp;&nbsp;&nbsp;SKU: ${esc(l.productCode)}</td></tr>` : '';
      const discRow = l.discountPct > 0
        ? `<tr><td class="item-disc" colspan="2">&nbsp;&nbsp;&nbsp;Discount (${l.discountPct}%)<span style="float:right;color:#c00">(${sym}${discAmt})</span></td></tr>`
        : '';
      return `<tr><td class="item-name" colspan="2">${esc(l.productName)}</td></tr>
      ${skuRow}
      <tr>
        <td class="item-sub">&nbsp;&nbsp;&nbsp;${l.quantity} &times; ${sym}${price}</td>
        <td class="r" style="font-weight:500">${sym}${total}</td>
      </tr>
      ${discRow}`;
    }).join('');

    // GST
    const taxPct = d.taxAmount > 0 && d.subTotal > 0
      ? ((d.taxAmount / (d.subTotal - d.discountAmount)) * 100).toFixed(0) : '0';
    let gstLine = '';
    if (d.taxAmount > 0) {
      const half = (d.taxAmount / 2).toFixed(2);
      gstLine = `<tr><td class="lbl">CGST (${(+taxPct/2).toFixed(1)}%)</td><td class="r">${sym}${half}</td></tr>
                 <tr><td class="lbl">SGST (${(+taxPct/2).toFixed(1)}%)</td><td class="r">${sym}${half}</td></tr>`;
    }

    // Barcode (Code-39 style)
    const moduleW = 1.6; const narrowW = moduleW; const wideW = moduleW * 2.5; const gapW = moduleW * 0.8; const barH = 42;
    const C39: Record<string, number[]> = {
      '0':[1,1,1,2,2],'1':[2,1,1,1,2],'2':[1,2,1,1,2],'3':[2,2,1,1,1],'4':[1,1,2,1,2],
      '5':[2,1,2,1,1],'6':[1,2,2,1,1],'7':[1,1,1,2,2],'8':[2,1,1,2,1],'9':[1,2,1,2,1],
      'A':[2,1,1,2,1],'B':[1,2,1,2,1],'C':[2,2,1,2,1],'D':[1,1,2,2,1],'E':[2,1,2,2,1],
      'F':[1,2,2,2,1],'G':[1,1,1,1,2],'H':[2,1,1,1,2],'I':[1,2,1,1,2],'J':[1,1,2,1,2],
      'K':[2,1,1,1,1],'L':[1,2,1,1,1],'M':[2,2,1,1,1],'N':[1,1,2,1,1],'O':[2,1,2,1,1],
      'P':[1,2,2,1,1],'Q':[1,1,1,2,1],'R':[2,1,1,2,1],'S':[1,2,1,2,1],'T':[1,1,2,2,1],
      'U':[2,1,1,1,2],'V':[1,2,1,1,2],'W':[2,2,1,1,2],'X':[1,1,2,1,2],'Y':[2,1,2,1,2],
      'Z':[1,2,2,1,2],'-':[1,1,1,2,2]
    };
    const bChars = Array.from(d.receiptNumber.replace(/[^A-Z0-9\-]/gi,'').toUpperCase()).slice(0,18);
    let bx = 4; let barRects = '';
    for (const c of bChars) {
      const p = C39[c] ?? C39['0'];
      for (let i = 0; i < 5; i++) {
        const w = p[i] === 2 ? wideW : narrowW;
        if (i % 2 === 0) barRects += `<rect x="${bx.toFixed(1)}" y="2" width="${w.toFixed(1)}" height="${barH}" fill="#111"/>`;
        bx += w + gapW;
      }
      bx += gapW;
    }
    const barcodeWidth = Math.min(bx + 4, 270);
    const qrData = `${d.receiptNumber}|${sym}${d.totalAmount.toFixed(2)}`;

    const saleDate = new Date(d.saleDate);
    const dateStr = saleDate.toLocaleDateString('en-IN',{day:'2-digit',month:'2-digit',year:'numeric'});
    const timeStr = saleDate.toLocaleTimeString('en-IN',{hour:'2-digit',minute:'2-digit',second:'2-digit',hour12:true});

    const html = `<!DOCTYPE html><html><head><meta charset="utf-8"/>
<title>${receiptTitle} ${d.receiptNumber}</title>
<script src="https://cdnjs.cloudflare.com/ajax/libs/qrcodejs/1.0.0/qrcode.min.js"><\/script>
<style>
  *{box-sizing:border-box;margin:0;padding:0}
  body{font-family:'Courier New',Courier,monospace;font-size:12px;color:#1a1a1a;background:#fff;
       width:302px;margin:0 auto;padding:10px 10px 36px}
  .center{text-align:center}
  .org-name{font-size:16px;font-weight:700;text-transform:uppercase;letter-spacing:.5px}
  .org-sub{font-size:10.5px;line-height:1.7;margin-top:3px;color:#444}
  .dashed{border:none;border-top:1px dashed #999;margin:7px 0}
  .solid{border:none;border-top:2px solid #333;margin:7px 0}
  .title-badge{display:inline-block;border:1px solid #555;padding:2px 10px;
    font-size:10px;font-weight:700;letter-spacing:1.5px;text-transform:uppercase;margin:4px 0 6px}
  ${d.status==='Voided' ? '.title-badge{border-color:#b91c1c;color:#b91c1c}' : ''}
  ${d.status==='Return' ? '.title-badge{border-color:#92400e;color:#92400e}' : ''}
  table.meta{width:100%;border-collapse:collapse;font-size:11px}
  table.meta td{padding:2.5px 2px;vertical-align:top}
  table.meta td:first-child{color:#555;width:42%;white-space:nowrap}
  table.meta td:last-child{font-weight:500}
  table.items{width:100%;border-collapse:collapse;font-size:11px}
  table.items thead th{font-size:10px;text-transform:uppercase;letter-spacing:.4px;
    padding:3px 2px;border-bottom:1px dashed #999;text-align:left}
  table.items thead th.r{text-align:right}
  table.items td{padding:3px 2px;vertical-align:top}
  table.items td.r{text-align:right}
  .item-name{font-weight:600;font-size:11.5px}
  .item-sub{color:#555;font-size:10.5px;padding-left:4px}
  .item-disc{color:#666;font-style:italic;font-size:10px;padding-left:4px}
  table.totals{width:100%;border-collapse:collapse;font-size:11px}
  table.totals td{padding:2.5px 2px;line-height:1.6}
  table.totals td.r{text-align:right}
  table.totals td.lbl{color:#444}
  .grand-row td{font-size:13.5px;font-weight:700;border-top:2px solid #333;border-bottom:2px solid #333;padding:4px 2px!important}
  .footer-msg{font-size:11.5px;font-weight:700;letter-spacing:.5px;margin:4px 0 2px}
  .footer-sub{font-size:10px;color:#555}
  .print-btn{display:block;width:100%;margin:0 0 10px;padding:10px;background:#111;color:#fff;
    border:none;border-radius:4px;font-family:'Courier New',monospace;font-size:13px;font-weight:700;
    letter-spacing:.5px;cursor:pointer;text-transform:uppercase}
  .print-btn:hover{background:#333}
  #qr-canvas img,#qr-canvas canvas{display:block;margin:0 auto}
  @media print{
    @page{size:80mm auto;margin:0}
    body{width:100%;max-width:100%;padding:4px 6px 40px}
    .print-btn{display:none!important}
  }
</style></head><body>

<button class="print-btn" onclick="window.print()">&#128438; Print Receipt</button>

<div class="center" style="padding:4px 0 6px">
  <div class="org-name">${orgName}</div>
  <div class="org-sub">
    ${compliance?.registeredAddress ? esc(compliance.registeredAddress).replace(/\n/g,', ') + '<br/>' : ''}
    ${this.orgProfile?.phone ? 'Tel: ' + esc(this.orgProfile.phone) + (compliance?.gstin ? ' &nbsp;|&nbsp; ' : '') : ''}
    ${compliance?.gstin ? 'GSTIN: ' + esc(compliance.gstin) : ''}
  </div>
</div>

<div class="solid"></div>
<div class="center"><span class="title-badge">${receiptTitle}</span></div>
<div class="dashed"></div>

<table class="meta"><tbody>
  <tr><td>Order #</td><td>${esc(d.receiptNumber)}</td></tr>
  <tr><td>Date</td><td>${dateStr}</td></tr>
  <tr><td>Time</td><td>${timeStr}</td></tr>
  <tr><td>Sold To</td><td>${esc(d.customerName ?? 'Walk-In')}</td></tr>
  ${d.customerPhone ? `<tr><td>Mobile</td><td>${esc(d.customerPhone)}</td></tr>` : ''}
  <tr><td>Payment</td><td>${esc(d.paymentMethod)}</td></tr>
  <tr><td>Status</td><td>${esc(d.status)}</td></tr>
</tbody></table>

<div class="dashed"></div>

<table class="items">
  <thead><tr><th style="width:65%">Item</th><th class="r">Amount</th></tr></thead>
  <tbody>${itemRows}</tbody>
</table>

<div class="dashed"></div>

<table class="totals"><tbody>
  <tr><td class="lbl">Subtotal</td><td class="r">${sym}${d.subTotal.toFixed(2)}</td></tr>
  ${d.discountAmount > 0 ? `<tr><td class="lbl">Discount</td><td class="r">(${sym}${d.discountAmount.toFixed(2)})</td></tr>` : ''}
  ${gstLine}
  <tr class="grand-row"><td>Total</td><td class="r">${sym}${d.totalAmount.toFixed(2)}</td></tr>
</tbody></table>

${d.notes ? `<div class="dashed"></div><div style="font-size:10.5px;color:#444;padding:2px">${esc(d.notes)}</div>` : ''}

<div class="solid" style="margin-top:8px"></div>
<div class="center" style="padding:6px 0">
  <div class="footer-msg">${isReturn ? 'Return processed successfully.' : 'Thank you for your purchase!'}</div>
  <div class="footer-sub">${isReturn ? 'Refund via original payment method.' : 'Keep this receipt for your records.'}</div>
</div>

<div class="dashed"></div>

<div class="center" style="padding:6px 0 2px">
  <svg width="${barcodeWidth}" height="58" viewBox="0 0 ${barcodeWidth} 58" xmlns="http://www.w3.org/2000/svg">
    ${barRects}
    <text x="${(barcodeWidth/2).toFixed(0)}" y="56" text-anchor="middle" font-size="8.5" fill="#444" font-family="Courier New,monospace">${d.receiptNumber}</text>
  </svg>
</div>

<div class="center" style="padding:4px 0 8px">
  <div id="qr-canvas"></div>
  <div style="font-size:9px;color:#888;margin-top:3px">Scan to verify</div>
</div>

<script>
  window.onload = function() {
    if (typeof QRCode !== 'undefined') {
      try {
        new QRCode(document.getElementById('qr-canvas'), {
          text: '${qrData.replace(/'/g,"\\'")}',
          width: 90, height: 90,
          colorDark: '#1a1a1a', colorLight: '#ffffff',
          correctLevel: QRCode.CorrectLevel.M
        });
      } catch(e) {}
    }
    window.addEventListener('afterprint', function(){ window.close(); });
    setTimeout(function(){ try { window.print(); } catch(e) {} }, 400);
  };
<\/script>
</body></html>`;

    const w = window.open('', '_blank');
    if (w) { w.document.write(html); w.document.close(); }
  }

  closeDetail(): void {
    this.showDetail.set(false);
    this.returnMode.set(false);
    this.voidingId.set(null);
  }

  paymentTone(method: string): BadgeTone { return PAYMENT_TONES[method] ?? 'neutral'; }

  statusTone(status: string): BadgeTone {
    if (status === 'Completed') return 'success';
    if (status === 'Return') return 'warning';
    return 'danger';
  }
}
