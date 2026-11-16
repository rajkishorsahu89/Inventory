import { Component, OnInit, OnDestroy, inject, signal, computed, HostListener, ElementRef, ViewChild } from '@angular/core';
import type { IScannerControls } from '@zxing/browser';
import { DatePipe, DecimalPipe, KeyValuePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { ToastService } from '../../core/toast/toast.service';
import { ComplianceProfileService, OrganisationComplianceProfile } from '../organisation/compliance-profile/compliance-profile.service';
import { OrganisationProfile, OrganisationProfileService } from '../organisation/organisation-profile/organisation-profile.service';
import { CreatePosSaleLineRequest, CustomerLoyaltyDto, PosCustomerDto, PosProductDto, PosVariantDto, PosService, PosSaleDetailDto } from './pos.service';

interface CartLine {
  productId?: string;
  productCode: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  discountPct: number;
}

const PAYMENT_OPTIONS: SelectOption[] = [
  { value: 'Cash', label: 'Cash' },
  { value: 'Card', label: 'Card' },
  { value: 'UPI', label: 'UPI' },
  { value: 'NetBanking', label: 'Net Banking' },
];

const GST_TYPE_OPTIONS: SelectOption[] = [
  { value: 'CGST_SGST', label: 'Intra-state (CGST + SGST)' },
  { value: 'IGST', label: 'Inter-state (IGST)' },
];

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-pos-sell',
  standalone: true,
  imports: [DatePipe, DecimalPipe, KeyValuePipe, FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SelectComponent, OrgCurrencyPipe],
  templateUrl: './pos-sell.component.html',
})
export class PosSellComponent implements OnInit, OnDestroy {
  private readonly posService = inject(PosService);
  private readonly toast = inject(ToastService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly elRef = inject(ElementRef);
  private readonly complianceService = inject(ComplianceProfileService);
  private readonly profileService = inject(OrganisationProfileService);

  @ViewChild('productInput') productInputEl?: ElementRef<HTMLInputElement>;
  @ViewChild('scannerVideo') scannerVideoEl?: ElementRef<HTMLVideoElement>;

  orgProfile: OrganisationProfile | null = null;
  orgCompliance: OrganisationComplianceProfile | null = null;
  lastSale = signal<PosSaleDetailDto | null>(null);

  readonly paymentOptions = PAYMENT_OPTIONS;
  readonly gstTypeOptions = GST_TYPE_OPTIONS;

  products = signal<PosProductDto[]>([]);
  productSearch = signal('');
  showProductDropdown = signal(false);
  selectedCategory = signal<string | null>(null);

  readonly categories = computed(() => {
    const cats = this.products()
      .map(p => p.category)
      .filter((c): c is string => !!c);
    return [...new Set(cats)].sort();
  });

  readonly visibleProducts = computed(() => {
    const cat = this.selectedCategory();
    if (!cat) return this.products();
    return this.products().filter(p => p.category === cat);
  });

  filteredProducts = computed(() => {
    const q = this.productSearch().toLowerCase().trim();
    if (!q) return this.products().slice(0, 10);
    return this.products()
      .filter(p => p.name.toLowerCase().includes(q) || p.sku.toLowerCase().includes(q))
      .slice(0, 10);
  });

  customers = signal<PosCustomerDto[]>([]);
  customerSearch = signal('');
  showCustomerDropdown = signal(false);

  filteredCustomers = computed(() => {
    const q = this.customerSearch().toLowerCase().trim();
    if (!q) return this.customers().slice(0, 8);
    return this.customers()
      .filter(c => c.name.toLowerCase().includes(q) || (c.phone ?? '').includes(q))
      .slice(0, 8);
  });

  cart = signal<CartLine[]>([]);
  saving = signal(false);
  error = signal('');
  success = signal('');

  newLine = { productId: undefined as string | undefined, productCode: '', productName: '', quantity: 1, unitPrice: 0, discountPct: 0 };

  customerName = '';
  customerPhone = '';
  customerAddress = '';
  notes = '';
  customerLoyalty = signal<CustomerLoyaltyDto | null>(null);

  private _discountAmount = signal(0);
  get discountAmount(): number { return this._discountAmount(); }
  set discountAmount(v: number) { this._discountAmount.set(Number(v) || 0); }

  private _taxPct = signal(0);
  get taxPct(): number { return this._taxPct(); }
  set taxPct(v: number) { this._taxPct.set(Number(v) || 0); }

  paymentMethodStr = signal('Cash');
  get paymentValue(): string { return this.paymentMethodStr(); }
  set paymentValue(v: string) { this.paymentMethodStr.set(v); }

  gstTypeStr = signal('CGST_SGST');
  get gstType(): string { return this.gstTypeStr(); }
  set gstType(v: string) { this.gstTypeStr.set(v); }

  private _cashTendered = signal(0);
  get cashTendered(): number { return this._cashTendered(); }
  set cashTendered(v: number) { this._cashTendered.set(Number(v) || 0); }

  readonly Math = Math;
  todayRevenue = signal(0);
  todayOrders = signal(0);
  todayAvgOrder = signal(0);
  sessionRevenue = signal(0);
  sessionOrders = signal(0);
  sessionItems = signal(0);

  mobileTab = signal<'products' | 'cart'>('products');
  previewImageUrl = signal<string | null>(null);

  showScanner = signal(false);
  manualBarcode = '';
  scannerError = signal('');
  scannerCameraError = signal('');
  scannerReady = signal(false);

  private cameraStream: MediaStream | null = null;
  private scanInterval: ReturnType<typeof setInterval> | null = null;
  private zxingControls: IScannerControls | null = null;

  // Scan debounce: require same value twice, then cooldown 1.5 s
  private lastScanValue: string | null = null;
  private lastScanTs = 0;
  private readonly SCAN_COOLDOWN_MS = 1500;

  openBarcodeScanner(): void {
    this.showScanner.set(true);
    this.manualBarcode = '';
    this.scannerError.set('');
    this.scannerCameraError.set('');
    this.scannerReady.set(false);
    this.lastScanValue = null;
    this.lastScanTs = 0;
    // Give Angular one tick to render the @if block and stamp the video element
    setTimeout(() => this.startCamera(), 80);
  }

  closeScanner(): void {
    this.stopCamera();
    this.showScanner.set(false);
  }

  private async startCamera(): Promise<void> {
    const videoEl = this.scannerVideoEl?.nativeElement;
    if (!videoEl) {
      this.scannerCameraError.set('Camera element not found — use the text input below.');
      return;
    }

    if (!navigator.mediaDevices?.getUserMedia) {
      this.scannerCameraError.set('Camera API not available in this browser — use the text input below.');
      return;
    }

    try {
      // Start camera stream first so the preview is visible immediately
      const stream = await navigator.mediaDevices.getUserMedia({
        video: { facingMode: { ideal: 'environment' }, width: { ideal: 1280 }, height: { ideal: 720 } },
      });
      this.cameraStream = stream;
      videoEl.srcObject = stream;
      await videoEl.play();
      this.scannerReady.set(true);

      // ZXing barcode detection — loaded on demand; falls back to text input if unavailable
      try {
        const [{ BrowserMultiFormatReader }, { BarcodeFormat, DecodeHintType }] = await Promise.all([
          import('@zxing/browser'),
          import('@zxing/library'),
        ]);
        const hints = new Map<number, unknown>();
        hints.set(DecodeHintType.POSSIBLE_FORMATS, [
          BarcodeFormat.QR_CODE,
          BarcodeFormat.CODE_128,
          BarcodeFormat.CODE_39,
          BarcodeFormat.EAN_13,
          BarcodeFormat.EAN_8,
          BarcodeFormat.UPC_A,
          BarcodeFormat.UPC_E,
          BarcodeFormat.CODABAR,
          BarcodeFormat.ITF,
        ]);
        hints.set(DecodeHintType.TRY_HARDER, true);
        const reader = new BrowserMultiFormatReader(hints, { delayBetweenScanAttempts: 100 });
        this.zxingControls = await reader.decodeFromVideoElement(videoEl, (result, _err) => {
          if (!result) return;
          const value = result.getText().trim();
          const now = Date.now();
          // Cooldown: ignore all scans for 1.5 s after the last accepted one
          if (now - this.lastScanTs < this.SCAN_COOLDOWN_MS) return;
          // Consistency: require two consecutive identical reads before acting
          if (value !== this.lastScanValue) { this.lastScanValue = value; return; }
          this.lastScanValue = null;
          this.lastScanTs = now;
          this.lookupBarcode(value);
        });
      } catch {
        this.scannerCameraError.set('Auto-detect unavailable — type the barcode below and press Enter.');
      }
    } catch (err: unknown) {
      const name = (err as { name?: string })?.name;
      if (name === 'NotAllowedError' || name === 'PermissionDeniedError') {
        this.scannerCameraError.set('Camera access denied — allow camera permission and try again, or use the text input.');
      } else if (name === 'NotFoundError' || name === 'DevicesNotFoundError') {
        this.scannerCameraError.set('No camera found on this device — use the text input below.');
      } else {
        this.scannerCameraError.set('Could not start camera — use the text input below.');
      }
    }
  }

  private stopCamera(): void {
    if (this.scanInterval) { clearInterval(this.scanInterval); this.scanInterval = null; }
    if (this.zxingControls) { try { this.zxingControls.stop(); } catch { /* ignore */ } this.zxingControls = null; }
    if (this.cameraStream) { this.cameraStream.getTracks().forEach(t => t.stop()); this.cameraStream = null; }
    const videoEl = this.scannerVideoEl?.nativeElement;
    if (videoEl) { videoEl.srcObject = null; }
    this.scannerReady.set(false);
  }

  ngOnDestroy(): void { this.stopCamera(); }

  lookupBarcode(barcode: string): void {
    const b = barcode.trim();
    if (!b) return;
    const bl = b.toLowerCase();
    const product = this.products().find(p =>
      p.sku.toLowerCase() === bl || p.name.toLowerCase() === bl ||
      ((p as any).barcode && (p as any).barcode.toLowerCase() === bl));
    if (product) { this.selectProduct(product); this.addLine(); this.closeScanner(); }
    else { this.scannerError.set(`No product found for "${barcode}".`); }
  }

  effectiveStock(p: PosProductDto): number { return p.currentStock; }

  loyaltyApplied = signal(false);
  private _loyaltyPointsToRedeem = signal(0);
  get loyaltyPointsToRedeem(): number { return this._loyaltyPointsToRedeem(); }
  set loyaltyPointsToRedeem(v: number) { this._loyaltyPointsToRedeem.set(Number(v) || 0); }

  showVariantPicker = signal(false);
  variantPickerProduct = signal<PosProductDto | null>(null);

  showReturnModal = signal(false);
  returnReceiptSearch = '';
  returnSaleLoading = signal(false);
  returnSaleDetail = signal<PosSaleDetailDto | null>(null);
  returnQtys = signal<Record<string, number>>({});
  returnReason = '';
  returnError = signal('');
  returnSaving = signal(false);

  setReturnQty(lineId: string, qty: number): void {
    this.returnQtys.update(m => ({ ...m, [lineId]: Math.max(0, Number(qty) || 0) }));
  }

  async lookupReturnSale(): Promise<void> {
    const receipt = this.returnReceiptSearch.trim();
    if (!receipt) return;
    this.returnSaleLoading.set(true);
    this.returnError.set('');
    this.returnSaleDetail.set(null);
    try {
      const sales = await this.posService.getSales();
      const found = sales.find(s => s.receiptNumber === receipt);
      if (!found) { this.returnError.set('Sale not found.'); return; }
      const detail = await this.posService.getSale(found.id);
      this.returnSaleDetail.set(detail);
      this.returnQtys.set({});
    } catch {
      this.returnError.set('Failed to load sale.');
    } finally {
      this.returnSaleLoading.set(false);
    }
  }

  async processReturn(): Promise<void> {
    const detail = this.returnSaleDetail();
    if (!detail) return;
    const lines = detail.lines
      .map(l => ({ saleLineId: l.id, returnQty: this.returnQtys()[l.id] ?? 0 }))
      .filter(l => l.returnQty > 0);
    if (!lines.length) { this.returnError.set('Select at least one item to return.'); return; }
    this.returnSaving.set(true);
    this.returnError.set('');
    try {
      await this.posService.returnSale(detail.id, { lines, reason: this.returnReason.trim() });
      this.toast.success('Return processed successfully.');
      this.showReturnModal.set(false);
      this.returnSaleDetail.set(null);
      this.returnReceiptSearch = '';
      this.returnReason = '';
      this.returnQtys.set({});
    } catch {
      this.returnError.set('Failed to process return.');
    } finally {
      this.returnSaving.set(false);
    }
  }

  subTotal = computed(() => this.cart().reduce((s, l) => s + l.quantity * l.unitPrice * (1 - l.discountPct / 100), 0));
  taxAmount = computed(() => (this.subTotal() - this._discountAmount() - this.effectivePointsDiscount()) * (this._taxPct() / 100));
  grandTotal = computed(() => this.subTotal() - this._discountAmount() - this.effectivePointsDiscount() + this.taxAmount());
  cgstAmount = computed(() => this.taxAmount() / 2);
  sgstAmount = computed(() => this.taxAmount() / 2);
  changeAmount = computed(() => Math.max(0, this._cashTendered() - this.grandTotal()));
  shortfall = computed(() => Math.max(0, this.grandTotal() - this._cashTendered()));

  maxRedeemablePoints = computed(() => {
    const loyalty = this.customerLoyalty();
    if (!loyalty) return 0;
    // Use pre-discount subtotal as base to avoid circular dependency with grandTotal
    return Math.min(loyalty.availablePoints, Math.floor((this.subTotal() - this._discountAmount()) / 0.10));
  });

  effectivePointsDiscount = computed(() => {
    const pts = Math.min(this._loyaltyPointsToRedeem(), this.maxRedeemablePoints());
    return pts * 0.10;
  });

  loyaltyDiscountPct(loyalty: CustomerLoyaltyDto): number {
    if (loyalty.tier === 'Gold') return 10;
    if (loyalty.tier === 'Silver') return 5;
    return 2;
  }

  applyLoyaltyDiscount(loyalty: CustomerLoyaltyDto): void {
    this.discountAmount = this.subTotal() * this.loyaltyDiscountPct(loyalty) / 100;
    this.loyaltyApplied.set(true);
  }

  removeLoyaltyDiscount(): void {
    this.discountAmount = 0;
    this.loyaltyApplied.set(false);
  }

  async ngOnInit(): Promise<void> {
    const [products, customers, compliance, profile, dashboard] = await Promise.all([
      this.posService.getProducts().catch(() => []),
      this.posService.getCustomers().catch(() => []),
      this.complianceService.get().catch(() => null),
      this.profileService.get().catch(() => null),
      this.posService.getDashboard().catch(() => null),
    ]);
    this.products.set(products);
    this.customers.set(customers);
    this.orgCompliance = compliance;
    this.orgProfile = profile;
    if (compliance?.defaultGstPct != null) this.taxPct = compliance.defaultGstPct;
    if (dashboard) {
      this.todayRevenue.set(dashboard.revenuToday);
      this.todayOrders.set(dashboard.totalSalesToday);
      this.todayAvgOrder.set(dashboard.avgSaleToday);
    }
  }

  @HostListener('document:keydown', ['$event'])
  onKeyDown(e: KeyboardEvent): void {
    if (e.key === 'Escape') {
      this.showProductDropdown.set(false);
      this.showCustomerDropdown.set(false);
      return;
    }
    const tag = (e.target as HTMLElement).tagName;
    if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') return;
    if (e.key === 'F2') { e.preventDefault(); this.focusProductSearch(); }
    if (e.key === 'F9') { e.preventDefault(); this.completeSale(); }
  }

  @HostListener('document:click', ['$event'])
  onDocClick(e: MouseEvent): void {
    if (!this.elRef.nativeElement.contains(e.target)) {
      this.showProductDropdown.set(false);
      this.showCustomerDropdown.set(false);
    }
  }

  focusProductSearch(): void {
    this.productInputEl?.nativeElement.focus();
  }

  isLowStock(p: PosProductDto): boolean {
    return p.currentStock > 0 && p.currentStock <= (p.reorderLevel || 5);
  }

  isOutOfStock(p: PosProductDto): boolean {
    return p.currentStock <= 0;
  }

  onProductSearchInput(val: string): void {
    this.productSearch.set(val);
    this.newLine.productName = val;
    this.showProductDropdown.set(val.length > 0);
  }

  selectProduct(p: PosProductDto): void {
    this.newLine.productId = p.id;
    this.newLine.productName = p.name;
    this.newLine.productCode = p.sku;
    this.newLine.unitPrice = p.unitPrice;
    this.productSearch.set(p.name);
    this.showProductDropdown.set(false);
    const inCart = this.cartQtyForProduct(p.id);
    const available = p.currentStock - inCart;
    if (available <= 0) {
      // addLine() fires immediately after and will show the precise "already at max" message
    } else if (this.isOutOfStock(p)) {
      this.toast.warning(`"${p.name}" is out of stock.`);
    } else if (available <= (p.reorderLevel || 5)) {
      this.toast.warning(`Low stock: only ${available} ${p.unit} remaining.`);
    }
  }

  onProductSelect(p: PosProductDto): void {
    if (p.variants?.length) {
      this.variantPickerProduct.set(p);
      this.showVariantPicker.set(true);
      this.showProductDropdown.set(false);
    } else {
      this.selectProduct(p);
      this.addLine();
    }
  }

  selectVariant(v: PosVariantDto): void {
    const p = this.variantPickerProduct()!;
    const attrLabel = Object.values(v.attributeValues).join(' / ');
    const displayName = `${p.name} — ${attrLabel}`;

    if (v.currentStock <= 0) {
      this.toast.warning(`"${displayName}" is out of stock.`);
      return;
    }

    const inCart = this.cart()
      .filter(l => l.productId === v.id)
      .reduce((s, l) => s + l.quantity, 0);
    const available = v.currentStock - inCart;

    if (available <= 0) {
      this.toast.warning(`"${displayName}" is already at max stock in cart (${v.currentStock}).`);
      return;
    }

    const existingIdx = this.cart().findIndex(l => l.productId === v.id);
    if (existingIdx !== -1) {
      this.cart.update(c => c.map((l, i) => i === existingIdx ? { ...l, quantity: l.quantity + 1 } : l));
    } else {
      this.cart.update(c => [...c, {
        productId: v.id,
        productCode: v.sku,
        productName: displayName,
        quantity: 1,
        unitPrice: v.unitPrice,
        discountPct: 0,
      }]);
    }

    this.showVariantPicker.set(false);
    this.variantPickerProduct.set(null);
    this.productSearch.set('');
    this.focusProductSearch();
  }

  onCustomerSearchInput(val: string): void {
    this.customerSearch.set(val);
    this.customerName = val;
    this.showCustomerDropdown.set(val.length > 0);
    if (!val) this.customerLoyalty.set(null);
  }

  selectCustomer(c: PosCustomerDto): void {
    this.customerName = c.name;
    this.customerPhone = c.phone ?? '';
    this.customerAddress = c.address ?? '';
    this.customerSearch.set(c.name);
    this.showCustomerDropdown.set(false);
    this.posService.getCustomerLoyalty(c.name).then(l => this.customerLoyalty.set(l));
  }

  private cartQtyForProduct(productId: string, excludeIndex = -1): number {
    return this.cart()
      .filter((l, i) => i !== excludeIndex && l.productId === productId)
      .reduce((s, l) => s + l.quantity, 0);
  }

  lineAtMaxStock(index: number): boolean {
    const line = this.cart()[index];
    if (!line?.productId) return false;
    const product = this.products().find(p => p.id === line.productId);
    if (!product) return false;
    const otherQty = this.cartQtyForProduct(line.productId, index);
    return line.quantity >= product.currentStock - otherQty;
  }

  updateLineQty(index: number, qty: number): void {
    const n = Math.max(1, Math.round(Number(qty) || 1));
    const line = this.cart()[index];
    if (line?.productId) {
      const product = this.products().find(p => p.id === line.productId);
      if (product) {
        const otherQty = this.cartQtyForProduct(line.productId, index);
        const maxQty = product.currentStock - otherQty;
        if (n > maxQty) {
          this.toast.warning(`Only ${product.currentStock} in stock.`);
          this.cart.update(c => c.map((l, i) => i === index ? { ...l, quantity: Math.max(1, maxQty) } : l));
          return;
        }
      }
    }
    this.cart.update(c => c.map((l, i) => i === index ? { ...l, quantity: n } : l));
  }

  addLine(): void {
    if (!this.newLine.productName.trim() || this.newLine.unitPrice <= 0) {
      this.error.set('Product name and unit price are required.');
      return;
    }
    const requested = this.newLine.quantity || 1;
    if (this.newLine.productId) {
      const product = this.products().find(p => p.id === this.newLine.productId);
      if (product) {
        const inCart = this.cartQtyForProduct(this.newLine.productId);
        const available = product.currentStock - inCart;
        if (available <= 0) {
          this.toast.warning(`"${product.name}" is already at max stock in cart (${product.currentStock}).`);
          return;
        }
        const addQty = Math.min(requested, available);
        if (addQty < requested) {
          this.toast.warning(`Only ${available} more of "${product.name}" available (${product.currentStock} in stock, ${inCart} in cart).`);
        }
        // Merge into existing cart line for this product
        const existingIndex = this.cart().findIndex(l => l.productId === this.newLine.productId);
        if (existingIndex !== -1) {
          this.cart.update(c => c.map((l, i) => i === existingIndex ? { ...l, quantity: l.quantity + addQty } : l));
          this.newLine = { productId: undefined, productCode: '', productName: '', quantity: 1, unitPrice: 0, discountPct: 0 };
          this.productSearch.set('');
          this.showProductDropdown.set(false);
          this.focusProductSearch();
          return;
        }
        this.newLine.quantity = addQty;
      }
    }
    this.error.set('');
    this.cart.update((c) => [...c, {
      productId: this.newLine.productId,
      productCode: this.newLine.productCode.trim() || `ITEM-${c.length + 1}`,
      productName: this.newLine.productName.trim(),
      quantity: this.newLine.quantity || 1,
      unitPrice: this.newLine.unitPrice,
      discountPct: this.newLine.discountPct || 0,
    }]);
    this.newLine = { productId: undefined, productCode: '', productName: '', quantity: 1, unitPrice: 0, discountPct: 0 };
    this.productSearch.set('');
    this.showProductDropdown.set(false);
    this.focusProductSearch();
  }

  removeLine(index: number): void {
    this.cart.update((c) => c.filter((_, i) => i !== index));
  }

  clearCart(): void {
    this.cart.set([]);
    this.customerName = '';
    this.customerPhone = '';
    this.customerAddress = '';
    this.discountAmount = 0;
    this.taxPct = 0;
    this.cashTendered = 0;
    this.notes = '';
    this.error.set('');
    this.success.set('');
    this.lastSale.set(null);
    this.customerLoyalty.set(null);
    this.loyaltyApplied.set(false);
    this.loyaltyPointsToRedeem = 0;
    this.newLine = { productId: undefined, productCode: '', productName: '', quantity: 1, unitPrice: 0, discountPct: 0 };
    this.productSearch.set('');
    this.customerSearch.set('');
    if (this.orgCompliance?.defaultGstPct != null) this.taxPct = this.orgCompliance.defaultGstPct;
  }

  printLastReceipt(): void {
    const d = this.lastSale();
    if (!d) return;
    const orgName = this.orgProfile?.name ?? 'Organisation';
    const compliance = this.orgCompliance;

    const lines = d.lines.map(l => `
      <tr>
        <td>${l.productName}${l.productCode ? `<br/><small>${l.productCode}</small>` : ''}</td>
        <td class="num">${l.quantity}</td>
        <td class="num">${this.orgCurrency.symbol()}${l.unitPrice.toFixed(2)}</td>
        <td class="num">${l.discountPct}%</td>
        <td class="num">${this.orgCurrency.symbol()}${l.lineTotal.toFixed(2)}</td>
      </tr>`).join('');

    let gstRows = '';
    if (d.taxAmount > 0) {
      const half = (d.taxAmount / 2).toFixed(2);
      gstRows = `<tr><td>CGST</td><td>${this.orgCurrency.symbol()}${half}</td></tr><tr><td>SGST</td><td>${this.orgCurrency.symbol()}${half}</td></tr>`;
    }
    const receiptTitle = compliance?.gstin ? 'Tax Invoice' : 'Sale Receipt';

    const html = `<!DOCTYPE html><html><head><meta charset="utf-8"/>
<title>${receiptTitle} ${d.receiptNumber}</title>
<style>
  body{font-family:Arial,sans-serif;font-size:12px;margin:32px;color:#111;max-width:720px}
  .org-header{border-bottom:2px solid #111;padding-bottom:12px;margin-bottom:16px;display:flex;justify-content:space-between;align-items:flex-start;gap:24px}
  .org-name{font-size:20px;font-weight:700;margin:0 0 4px}
  .org-addr{color:#555;font-size:11px;line-height:1.5}
  .org-ids{text-align:right;font-size:11px}
  .org-ids div{margin-bottom:2px}
  .receipt-title{font-size:14px;font-weight:600;margin:0 0 12px}
  .meta{display:grid;grid-template-columns:repeat(3,1fr);gap:12px;margin-bottom:16px;background:#f8f8f8;padding:10px 12px;border-radius:4px}
  .label{font-size:10px;color:#666;text-transform:uppercase;letter-spacing:.04em;display:block}
  .val{font-weight:600}
  table{width:100%;border-collapse:collapse;margin-bottom:12px}
  th{font-size:10px;text-transform:uppercase;color:#666;padding:5px 6px;border-bottom:1px solid #ddd;text-align:left}
  td{padding:6px;border-bottom:1px solid #f0f0f0;vertical-align:top}
  .num{text-align:right}
  .totals{margin-left:auto;width:240px;border-collapse:collapse}
  .totals td{padding:3px 6px;border:none}
  .totals td:first-child{color:#666}
  .totals td:last-child{text-align:right}
  .total-row td{font-weight:700;font-size:14px;border-top:2px solid #111;padding-top:6px}
  .thanks{text-align:center;color:#666;margin-top:24px;font-style:italic;border-top:1px solid #eee;padding-top:12px}
  @media print{body{margin:0}}
</style></head><body>
<div class="org-header">
  <div><p class="org-name">${orgName}</p>
    ${compliance?.registeredAddress ? `<div class="org-addr">${compliance.registeredAddress.replace(/\n/g, '<br/>')}</div>` : ''}
  </div>
  <div class="org-ids">
    ${compliance?.gstin ? `<div><span class="label">GSTIN</span> <span class="val">${compliance.gstin}</span></div>` : ''}
    ${compliance?.pan   ? `<div><span class="label">PAN</span> <span class="val">${compliance.pan}</span></div>` : ''}
  </div>
</div>
<p class="receipt-title">${receiptTitle}</p>
<div class="meta">
  <div><span class="label">Receipt #</span><span class="val">${d.receiptNumber}</span></div>
  <div><span class="label">Date</span><span class="val">${new Date(d.saleDate).toLocaleString('en-IN')}</span></div>
  <div><span class="label">Payment</span><span class="val">${d.paymentMethod}</span></div>
  ${d.customerName ? `<div><span class="label">Customer</span><span class="val">${d.customerName}</span></div>` : ''}
  ${d.customerPhone ? `<div><span class="label">Phone</span><span class="val">${d.customerPhone}</span></div>` : ''}
</div>
<table>
  <thead><tr><th>Item</th><th class="num">Qty</th><th class="num">Price</th><th class="num">Disc%</th><th class="num">Total</th></tr></thead>
  <tbody>${lines}</tbody>
</table>
<table class="totals"><tbody>
  <tr><td>Sub-total</td><td>${this.orgCurrency.symbol()}${d.subTotal.toFixed(2)}</td></tr>
  ${d.discountAmount > 0 ? `<tr><td>Discount</td><td style="color:#b91c1c">−${this.orgCurrency.symbol()}${d.discountAmount.toFixed(2)}</td></tr>` : ''}
  ${gstRows}
  ${d.taxAmount > 0 ? `<tr><td><em>Total GST</em></td><td><em>${this.orgCurrency.symbol()}${d.taxAmount.toFixed(2)}</em></td></tr>` : ''}
  <tr class="total-row"><td>Total</td><td>${this.orgCurrency.symbol()}${d.totalAmount.toFixed(2)}</td></tr>
</tbody></table>
<p class="thanks">Thank you for your purchase!</p>
<script>window.onload=function(){window.addEventListener(\"afterprint\",function(){window.close()});window.print()}<\/script>
</body></html>`;

    const w = window.open('', '_blank');
    if (w) { w.document.write(html); w.document.close(); }
  }

  async completeSale(): Promise<void> {
    if (this.cart().length === 0) { this.error.set('Add at least one item.'); return; }
    this.saving.set(true);
    this.error.set('');
    this.success.set('');
    try {
      const lines: CreatePosSaleLineRequest[] = this.cart().map((l) => ({
        productId: l.productId ?? null,
        productCode: l.productCode,
        productName: l.productName,
        quantity: l.quantity,
        unitPrice: l.unitPrice,
        discountPct: l.discountPct,
      }));

      const result = await this.posService.createSale({
        saleDate: new Date().toISOString(),
        customerName: this.customerName.trim() || null,
        customerPhone: this.customerPhone.trim() || null,
        customerAddress: this.customerAddress.trim() || null,
        discountAmount: this.discountAmount + this.effectivePointsDiscount(),
        taxAmount: this.taxAmount(),
        paymentMethod: this.paymentMethodStr(),
        notes: this.notes.trim() || null,
        lines,
      });

      this.success.set(`Sale recorded — receipt ${result.receiptNumber}`);
      this.toast.success('Sale completed!');
      const saleTotal = this.grandTotal();
      const saleItemCount = this.cart().reduce((s, l) => s + l.quantity, 0);
      const saleDetail = await this.posService.getSale(result.id).catch(() => null);
      this.lastSale.set(saleDetail);
      this.sessionRevenue.update(v => v + saleTotal);
      this.sessionOrders.update(v => v + 1);
      this.sessionItems.update(v => v + saleItemCount);
      this.clearCart();
      // Restore lastSale after clearCart resets it (clearCart clears success too so we reset)
      this.success.set(`Sale recorded — receipt ${result.receiptNumber}`);
      if (saleDetail) this.lastSale.set(saleDetail);
      this.posService.getProducts().then(p => this.products.set(p)).catch(() => {});
      this.posService.getCustomers().then(c => this.customers.set(c)).catch(() => {});
    } catch {
      this.error.set('Could not record sale. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }
}
