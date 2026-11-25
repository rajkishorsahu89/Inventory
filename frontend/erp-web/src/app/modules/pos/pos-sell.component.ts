import { Component, OnInit, OnDestroy, inject, signal, computed, effect, untracked, HostListener, ElementRef, ViewChild } from '@angular/core';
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
import { CreatePosSaleLineRequest, CustomerLoyaltyDto, PosCustomerDto, PosDiscountRuleDto, PosHardwareSettingsDto, PosProductDto, PosVariantDto, PosService, PosSaleDetailDto, PosSalePaymentRequest } from './pos.service';
import { PosOfflineQueueService } from './pos-offline-queue.service';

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
  readonly offlineQueue = inject(PosOfflineQueueService);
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
  readonly GST_STANDARD_SLABS = [0, 5, 12, 18, 28];
  gstSlabs = this.GST_STANDARD_SLABS;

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

  // Split payment (Gap 3)
  splitMode = signal(false);
  splitPayments = signal<{ method: string; amount: number }[]>([]);
  readonly splitTotal = computed(() => this.splitPayments().reduce((s, p) => s + p.amount, 0));
  readonly splitRemaining = computed(() => Math.max(0, this.grandTotal() - this.splitTotal()));
  newSplitMethod = 'Cash';
  newSplitAmount = 0;

  // Offline queue (Gap 4)
  readonly offlinePending = computed(() => this.offlineQueue.pendingCount);
  private onlineHandler = () => this.syncOfflineQueue();

  // Category discounts (Gap 5)
  applicableDiscounts = signal<PosDiscountRuleDto[]>([]);
  readonly discountFromRules = computed(() => {
    const sub = this.subTotal();
    return this.applicableDiscounts().reduce((best, r) => {
      const d = sub * (r.discountPct / 100);
      return d > best ? d : best;
    }, 0);
  });

  // Re-fetch applicable discount rules whenever the cart changes
  private readonly _cartDiscountEffect = effect(() => {
    this.cart(); // track
    untracked(() => this.refreshApplicableDiscounts());
  });

  // Hardware settings (Gap 2)
  hardwareSettings: PosHardwareSettingsDto | null = null;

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
  todayItems = signal(0);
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

  ngOnDestroy(): void {
    this.stopCamera();
    if (this._scanTimer) clearTimeout(this._scanTimer);
    window.removeEventListener('online', this.onlineHandler);
  }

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
    const [products, customers, compliance, profile, dashboard, hwSettings] = await Promise.all([
      this.posService.getProducts().catch(() => []),
      this.posService.getCustomers().catch(() => []),
      this.complianceService.get().catch(() => null),
      this.profileService.get().catch(() => null),
      this.posService.getDashboard().catch(() => null),
      this.posService.getHardwareSettings().catch(() => null),
    ]);
    this.products.set(products);
    this.customers.set(customers);
    this.orgCompliance = compliance;
    this.orgProfile = profile;
    this.hardwareSettings = hwSettings;
    if (compliance?.defaultGstPct != null) {
      this.taxPct = compliance.defaultGstPct;
      const def = compliance.defaultGstPct;
      if (!this.GST_STANDARD_SLABS.includes(def)) {
        this.gstSlabs = [...this.GST_STANDARD_SLABS, def].sort((a, b) => a - b);
      }
    }
    if (dashboard) {
      this.todayRevenue.set(dashboard.revenuToday);
      this.todayOrders.set(dashboard.totalSalesToday);
      this.todayAvgOrder.set(dashboard.avgSaleToday);
      this.todayItems.set(dashboard.itemsSoldToday);
    }
    window.addEventListener('online', this.onlineHandler);
    if (this.offlineQueue.pendingCount > 0 && this.offlineQueue.isOnline)
      this.syncOfflineQueue();
  }

  // Hardware barcode scanner buffer — USB HID scanners emit keystrokes at < 30ms intervals
  private _scanBuffer = '';
  private _scanLastTs = 0;
  private _scanTimer: ReturnType<typeof setTimeout> | null = null;

  @HostListener('document:keydown', ['$event'])
  onKeyDown(e: KeyboardEvent): void {
    if (e.key === 'Escape') {
      this.showProductDropdown.set(false);
      this.showCustomerDropdown.set(false);
      return;
    }

    // Hardware scanner detection — intercept rapid keystroke sequences from any context
    const now = Date.now();
    const gap = now - this._scanLastTs;
    this._scanLastTs = now;
    const inInput = ['INPUT','TEXTAREA','SELECT'].includes((e.target as HTMLElement).tagName);

    if (e.key === 'Enter' && this._scanBuffer.length >= 3) {
      // Enter received after rapid buffer — treat as scanned barcode
      const code = this._scanBuffer;
      this._scanBuffer = '';
      if (this._scanTimer) { clearTimeout(this._scanTimer); this._scanTimer = null; }
      e.preventDefault();
      this.lookupBarcode(code);
      return;
    }

    // Accumulate printable chars that arrive fast (< 80ms) — scanner speed, not human typing
    if (e.key.length === 1 && gap < 80) {
      this._scanBuffer += e.key;
      // Safety flush if no Enter arrives within 200ms
      if (this._scanTimer) clearTimeout(this._scanTimer);
      this._scanTimer = setTimeout(() => { this._scanBuffer = ''; this._scanTimer = null; }, 200);
      return;
    }

    // First char of a potential scan or slow human typing — start buffer but don't swallow yet
    if (e.key.length === 1 && !inInput) {
      this._scanBuffer = e.key;
      if (this._scanTimer) clearTimeout(this._scanTimer);
      this._scanTimer = setTimeout(() => { this._scanBuffer = ''; this._scanTimer = null; }, 200);
    } else if (e.key.length !== 1) {
      // Non-printable key resets the buffer
      this._scanBuffer = '';
    }

    if (inInput) return;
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
    if (p.taxRatePercent > 0) {
      this.taxPct = p.taxRatePercent;
      if (!this.gstSlabs.includes(p.taxRatePercent)) {
        this.gstSlabs = [...this.GST_STANDARD_SLABS, p.taxRatePercent].sort((a, b) => a - b);
      }
    }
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
    // Escape HTML to prevent XSS in the print window (product names, notes etc. come from DB)
    const esc = (s: string | null | undefined) =>
      (s ?? '').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;').replace(/'/g,'&#39;');
    const orgName = esc(this.orgProfile?.name ?? 'Organisation');
    const compliance = this.orgCompliance;
    const sym = this.orgCurrency.symbol();
    const receiptTitle = compliance?.gstin ? 'TAX INVOICE' : 'SALE RECEIPT';

    // Build item rows — name on row 1, qty × price on row 2, optional discount row
    const itemRows = d.lines.map(l => {
      const total = l.lineTotal.toFixed(2);
      const price = l.unitPrice.toFixed(2);
      const discAmt = (l.unitPrice * l.quantity * l.discountPct / 100).toFixed(2);
      const discRow = l.discountPct > 0
        ? `<tr><td class="item-disc" colspan="2">&nbsp;&nbsp;&nbsp;Discount (${l.discountPct}%)<span style="float:right;color:#c00">(${sym}${discAmt})</span></td></tr>`
        : '';
      const skuRow = l.productCode ? `<tr><td class="item-sub" colspan="2" style="color:#888;font-size:9.5px">&nbsp;&nbsp;&nbsp;SKU: ${esc(l.productCode)}</td></tr>` : '';
      return `<tr>
        <td class="item-name" colspan="2">${esc(l.productName)}</td>
      </tr>
      ${skuRow}
      <tr>
        <td class="item-sub">&nbsp;&nbsp;&nbsp;${l.quantity} &times; ${sym}${price}</td>
        <td class="r" style="font-weight:500">${sym}${total}</td>
      </tr>
      ${discRow}`;
    }).join('');

    // GST breakdown
    const taxPct = d.taxAmount > 0 && d.subTotal > 0
      ? ((d.taxAmount / (d.subTotal - d.discountAmount)) * 100).toFixed(0)
      : '0';
    let gstLine = '';
    if (d.taxAmount > 0) {
      const half = (d.taxAmount / 2).toFixed(2);
      const useIgst = this.gstTypeStr() === 'IGST';
      gstLine = useIgst
        ? `<tr><td>${taxPct}%</td><td class="r">${sym}${d.taxAmount.toFixed(2)}</td></tr>`
        : `<tr><td>CGST (${(+taxPct/2).toFixed(1)}%)</td><td class="r">${sym}${half}</td></tr>
           <tr><td>SGST (${(+taxPct/2).toFixed(1)}%)</td><td class="r">${sym}${half}</td></tr>`;
    }

    const tendered = this.cashTendered;
    const change = tendered > 0 ? Math.max(0, tendered - d.totalAmount) : 0;

    // SVG barcode — Code-39-style alternating wide/narrow bars
    const barcodeChars = d.receiptNumber.replace(/[^A-Z0-9\-]/gi, '').toUpperCase();
    const moduleW = 1.6;
    const narrowW = moduleW;
    const wideW = moduleW * 2.5;
    const gapW = moduleW * 0.8;
    const barH = 42;
    // Code-39: each char encoded as 5 bars (3 narrow + 2 wide) + 4 gaps
    const C39_PATTERNS: Record<string, number[]> = {
      '0':[1,1,1,2,2],'1':[2,1,1,1,2],'2':[1,2,1,1,2],'3':[2,2,1,1,1],
      '4':[1,1,2,1,2],'5':[2,1,2,1,1],'6':[1,2,2,1,1],'7':[1,1,1,2,2],
      'A':[2,1,1,2,1],'B':[1,2,1,2,1],'C':[2,2,1,2,1],'D':[1,1,2,2,1],
      'E':[2,1,2,2,1],'F':[1,2,2,2,1],'G':[1,1,1,1,2],'H':[2,1,1,1,2],
      'I':[1,2,1,1,2],'J':[1,1,2,1,2],'K':[2,1,1,1,1],'L':[1,2,1,1,1],
      'M':[2,2,1,1,1],'N':[1,1,2,1,1],'O':[2,1,2,1,1],'P':[1,2,2,1,1],
      'Q':[1,1,1,2,1],'R':[2,1,1,2,1],'S':[1,2,1,2,1],'T':[1,1,2,2,1],
      'U':[2,1,1,1,2],'V':[1,2,1,1,2],'W':[2,2,1,1,2],'X':[1,1,2,1,2],
      'Y':[2,1,2,1,2],'Z':[1,2,2,1,2],'-':[1,1,1,2,2]
    };
    const bChars = Array.from(barcodeChars).slice(0, 18);
    let bx2 = 4;
    let barRects = '';
    for (const c of bChars) {
      const p = C39_PATTERNS[c] ?? C39_PATTERNS['0'];
      for (let i = 0; i < 5; i++) {
        const w = p[i] === 2 ? wideW : narrowW;
        if (i % 2 === 0) barRects += `<rect x="${bx2.toFixed(1)}" y="2" width="${w.toFixed(1)}" height="${barH}" fill="#111"/>`;
        bx2 += w + gapW;
      }
      bx2 += gapW;
    }
    const barcodeWidth = Math.min(bx2 + 4, 270);

    const saleDate = new Date(d.saleDate);
    const dateStr = saleDate.toLocaleDateString('en-IN',{day:'2-digit',month:'2-digit',year:'numeric'});
    const timeStr = saleDate.toLocaleTimeString('en-IN',{hour:'2-digit',minute:'2-digit',second:'2-digit',hour12:true});

    // QR code data: receipt number + total
    const qrData = `${d.receiptNumber}|${sym}${d.totalAmount.toFixed(2)}`;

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
  .change-row td{font-size:12px;font-weight:700}
  .footer-msg{font-size:11.5px;font-weight:700;letter-spacing:.5px;margin:4px 0 2px}
  .footer-sub{font-size:10px;color:#555}
  #qr-canvas{margin:6px auto 0;display:block}
  #qr-canvas img,#qr-canvas canvas{display:block;margin:0 auto}
  .print-btn{display:block;width:100%;margin:0 0 10px;padding:10px;background:#111;color:#fff;
    border:none;border-radius:4px;font-family:'Courier New',monospace;font-size:13px;font-weight:700;
    letter-spacing:.5px;cursor:pointer;text-transform:uppercase}
  .print-btn:hover{background:#333}
  @media print{
    @page{size:80mm auto;margin:0}
    body{width:100%;max-width:100%;padding:4px 6px 40px}
    .print-btn{display:none!important}
  }
</style></head><body>

<button class="print-btn" onclick="window.print()">&#128438; Print Receipt</button>

<!-- Header -->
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

<!-- Meta -->
<table class="meta"><tbody>
  <tr><td>Order #</td><td>${esc(d.receiptNumber)}</td></tr>
  <tr><td>Date</td><td>${dateStr}</td></tr>
  <tr><td>Time</td><td>${timeStr}</td></tr>
  <tr><td>Sold To</td><td>${esc(d.customerName ?? 'Walk-In')}</td></tr>
  ${d.customerPhone ? `<tr><td>Mobile</td><td>${esc(d.customerPhone)}</td></tr>` : ''}
  <tr><td>Payment</td><td>${esc(d.paymentMethod)}</td></tr>
</tbody></table>

<div class="dashed"></div>

<!-- Items -->
<table class="items">
  <thead><tr><th style="width:65%">Item</th><th class="r">Amount</th></tr></thead>
  <tbody>${itemRows}</tbody>
</table>

<div class="dashed"></div>

<!-- Totals -->
<table class="totals"><tbody>
  <tr><td class="lbl">Subtotal</td><td class="r">${sym}${d.subTotal.toFixed(2)}</td></tr>
  ${d.discountAmount > 0 ? `<tr><td class="lbl">Discount</td><td class="r">(${sym}${d.discountAmount.toFixed(2)})</td></tr>` : ''}
  ${gstLine}
  <tr class="grand-row"><td>Total</td><td class="r">${sym}${d.totalAmount.toFixed(2)}</td></tr>
</tbody></table>

${tendered > 0 ? `
<div class="dashed"></div>
<table class="totals"><tbody>
  <tr><td class="lbl">Cash Tendered</td><td class="r">${sym}${tendered.toFixed(2)}</td></tr>
  <tr class="change-row"><td>Change Due</td><td class="r">${sym}${change.toFixed(2)}</td></tr>
</tbody></table>` : ''}

${d.notes ? `<div class="dashed"></div><div style="font-size:10.5px;color:#444;padding:2px">${esc(d.notes)}</div>` : ''}

<div class="solid" style="margin-top:8px"></div>

<!-- Footer message -->
<div class="center" style="padding:6px 0">
  <div class="footer-msg">Thank you for your purchase!</div>
  <div class="footer-sub">Keep this receipt for your records.</div>
</div>

<div class="dashed"></div>

<!-- Barcode -->
<div class="center" style="padding:6px 0 2px">
  <svg width="${barcodeWidth}" height="58" viewBox="0 0 ${barcodeWidth} 58" xmlns="http://www.w3.org/2000/svg">
    ${barRects}
    <text x="${(barcodeWidth/2).toFixed(0)}" y="56" text-anchor="middle" font-size="8.5" fill="#444" font-family="Courier New,monospace">${d.receiptNumber}</text>
  </svg>
</div>

<!-- QR Code -->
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
    // Auto-print attempt — may be blocked by browser; button above is the fallback
    setTimeout(function(){ try { window.print(); } catch(e) {} }, 400);
  };
<\/script>
</body></html>`;

    const w = window.open('', '_blank');
    if (w) { w.document.write(html); w.document.close(); }
  }

  toggleSplitMode(): void {
    this.splitMode.update(v => !v);
    if (!this.splitMode()) this.splitPayments.set([]);
  }

  addSplitPayment(): void {
    const amount = Number(this.newSplitAmount) || 0;
    if (!this.newSplitMethod || amount <= 0) return;
    this.splitPayments.update(ps => [...ps, { method: this.newSplitMethod, amount }]);
    this.newSplitAmount = 0;
  }

  removeSplitPayment(i: number): void {
    this.splitPayments.update(ps => ps.filter((_, idx) => idx !== i));
  }

  async refreshApplicableDiscounts(): Promise<void> {
    const cart = this.cart();
    if (!cart.length) { this.applicableDiscounts.set([]); return; }
    const cats = [...new Set(cart.map(l => {
      const p = this.products().find(pr => pr.id === l.productId);
      return p?.category ?? '';
    }).filter(Boolean))];
    if (!cats.length) { this.applicableDiscounts.set([]); return; }
    try {
      const rules = await this.posService.getApplicableDiscounts(cats, this.subTotal());
      this.applicableDiscounts.set(rules);
      // Auto-apply best matching rule discount (overrides manual only when rules apply)
      const best = this.discountFromRules();
      if (best > 0) this._discountAmount.set(best);
      else if (!this.loyaltyApplied()) this._discountAmount.set(0);
    } catch { this.applicableDiscounts.set([]); }
  }

  async syncOfflineQueue(): Promise<void> {
    const pending = this.offlineQueue.getPending();
    if (!pending.length) return;
    let synced = 0;
    for (let i = pending.length - 1; i >= 0; i--) {
      try {
        await this.posService.createSale(pending[i].sale);
        this.offlineQueue.dequeue(i);
        synced++;
      } catch { break; }
    }
    if (synced > 0) this.toast.success(`${synced} offline sale${synced > 1 ? 's' : ''} synced.`);
  }

  private buildSaleRequest(): Parameters<PosService['createSale']>[0] {
    const lines: CreatePosSaleLineRequest[] = this.cart().map((l) => ({
      productId: l.productId ?? null,
      productCode: l.productCode,
      productName: l.productName,
      quantity: l.quantity,
      unitPrice: l.unitPrice,
      discountPct: l.discountPct,
    }));
    const payments: PosSalePaymentRequest[] | undefined = this.splitMode() && this.splitPayments().length > 0
      ? this.splitPayments().map(p => ({ method: p.method, amount: p.amount }))
      : undefined;
    return {
      saleDate: new Date().toISOString(),
      customerName: this.customerName.trim() || null,
      customerPhone: this.customerPhone.trim() || null,
      customerAddress: this.customerAddress.trim() || null,
      discountAmount: this.discountAmount + this.effectivePointsDiscount(),
      taxAmount: this.taxAmount(),
      paymentMethod: this.paymentMethodStr(),
      notes: this.notes.trim() || null,
      lines,
      payments,
    };
  }

  async completeSale(): Promise<void> {
    if (this.cart().length === 0) { this.error.set('Add at least one item.'); return; }
    this.saving.set(true);
    this.error.set('');
    this.success.set('');

    const saleRequest = this.buildSaleRequest();

    // Offline fallback
    if (!this.offlineQueue.isOnline) {
      this.offlineQueue.enqueue(saleRequest);
      this.toast.warning('Saved offline. Will sync when connection is restored.');
      this.clearCart();
      this.saving.set(false);
      return;
    }

    try {
      const result = await this.posService.createSale(saleRequest);

      // Cash drawer webhook (Gap 2)
      const drawerUrl = this.hardwareSettings?.cashDrawerWebhookUrl;
      if (drawerUrl) {
        fetch(drawerUrl, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ receiptNumber: result.receiptNumber, totalAmount: this.grandTotal() }) }).catch(() => {});
      }

      this.success.set(`Sale recorded — receipt ${result.receiptNumber}`);
      this.toast.success('Sale completed!');
      const saleTotal = this.grandTotal();
      const saleItemCount = this.cart().reduce((s, l) => s + l.quantity, 0);
      const saleDetail = await this.posService.getSale(result.id).catch(() => null);
      this.lastSale.set(saleDetail);
      this.sessionRevenue.update(v => v + saleTotal);
      this.sessionOrders.update(v => v + 1);
      this.sessionItems.update(v => v + saleItemCount);
      this.todayItems.update(v => v + saleItemCount);
      this.clearCart();
      this.success.set(`Sale recorded — receipt ${result.receiptNumber}`);
      if (saleDetail) {
        this.lastSale.set(saleDetail);
        // Auto-print receipt (Gap 2)
        if (this.hardwareSettings?.printReceiptOnSale) {
          setTimeout(() => this.printLastReceipt(), 300);
        }
      }
      this.posService.getProducts().then(p => this.products.set(p)).catch(() => {});
      this.posService.getCustomers().then(c => this.customers.set(c)).catch(() => {});
    } catch (err: unknown) {
      const isNetworkError = !navigator.onLine || (err as any)?.status === 0;
      if (isNetworkError) {
        this.offlineQueue.enqueue(saleRequest);
        this.toast.warning('Saved offline. Will sync when connection is restored.');
        this.clearCart();
      } else {
        this.error.set('Could not record sale. Please try again.');
      }
    } finally {
      this.saving.set(false);
    }
  }
}
