import { Component, OnInit, inject, signal, computed, HostListener, ElementRef, ViewChild } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { ToastService } from '../../core/toast/toast.service';
import { ComplianceProfileService } from '../organisation/compliance-profile/compliance-profile.service';
import { CreatePosSaleLineRequest, PosCustomerDto, PosProductDto, PosService } from './pos.service';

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

@Component({
  selector: 'app-pos-sell',
  standalone: true,
  imports: [DecimalPipe, FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './pos-sell.component.html',
})
export class PosSellComponent implements OnInit {
  private readonly posService = inject(PosService);
  private readonly toast = inject(ToastService);
  private readonly elRef = inject(ElementRef);
  private readonly complianceService = inject(ComplianceProfileService);

  @ViewChild('productInput') productInputEl?: ElementRef<HTMLInputElement>;

  readonly paymentOptions = PAYMENT_OPTIONS;
  readonly gstTypeOptions = GST_TYPE_OPTIONS;

  products = signal<PosProductDto[]>([]);
  productSearch = signal('');
  showProductDropdown = signal(false);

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

  subTotal = computed(() => this.cart().reduce((s, l) => s + l.quantity * l.unitPrice * (1 - l.discountPct / 100), 0));
  taxAmount = computed(() => (this.subTotal() - this._discountAmount()) * (this._taxPct() / 100));
  grandTotal = computed(() => this.subTotal() - this._discountAmount() + this.taxAmount());
  cgstAmount = computed(() => this.taxAmount() / 2);
  sgstAmount = computed(() => this.taxAmount() / 2);
  changeAmount = computed(() => Math.max(0, this._cashTendered() - this.grandTotal()));
  shortfall = computed(() => Math.max(0, this.grandTotal() - this._cashTendered()));

  async ngOnInit(): Promise<void> {
    const [products, customers, compliance] = await Promise.all([
      this.posService.getProducts().catch(() => []),
      this.posService.getCustomers().catch(() => []),
      this.complianceService.get().catch(() => null),
    ]);
    this.products.set(products);
    this.customers.set(customers);
    if (compliance?.defaultGstPct != null) this.taxPct = compliance.defaultGstPct;
  }

  @HostListener('document:keydown', ['$event'])
  onKeyDown(e: KeyboardEvent): void {
    const tag = (e.target as HTMLElement).tagName;
    if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') {
      if (e.key === 'Escape') { this.showProductDropdown.set(false); this.showCustomerDropdown.set(false); }
      return;
    }
    if (e.key === 'F2') { e.preventDefault(); this.focusProductSearch(); }
    if (e.key === 'F9') { e.preventDefault(); this.completeSale(); }
  }

  @HostListener('document:click', ['$event'])
  onDocClick(e: MouseEvent): void {
    if (!this.elRef.nativeElement.contains(e.target)) {
      this.showProductDropdown.set(false);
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
    if (this.isOutOfStock(p)) this.toast.warning(`"${p.name}" is out of stock.`);
    else if (this.isLowStock(p)) this.toast.warning(`Low stock: only ${p.currentStock} ${p.unit} remaining.`);
  }

  onCustomerSearchInput(val: string): void {
    this.customerSearch.set(val);
    this.customerName = val;
    this.showCustomerDropdown.set(val.length > 0);
  }

  selectCustomer(c: PosCustomerDto): void {
    this.customerName = c.name;
    this.customerPhone = c.phone ?? '';
    this.customerAddress = c.address ?? '';
    this.customerSearch.set(c.name);
    this.showCustomerDropdown.set(false);
  }

  updateLineQty(index: number, qty: number): void {
    const n = Math.max(1, Math.round(Number(qty) || 1));
    this.cart.update(c => c.map((l, i) => i === index ? { ...l, quantity: n } : l));
  }

  addLine(): void {
    if (!this.newLine.productName.trim() || this.newLine.unitPrice <= 0) {
      this.error.set('Product name and unit price are required.');
      return;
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
    this.newLine = { productId: undefined, productCode: '', productName: '', quantity: 1, unitPrice: 0, discountPct: 0 };
    this.productSearch.set('');
    this.customerSearch.set('');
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
        discountAmount: this.discountAmount,
        taxAmount: this.taxAmount(),
        paymentMethod: this.paymentMethodStr(),
        notes: this.notes.trim() || null,
        lines,
      });

      this.success.set(`Sale recorded — receipt ${result.receiptNumber}`);
      this.toast.success('Sale completed!');
      this.clearCart();
      this.posService.getCustomers().then(c => this.customers.set(c)).catch(() => {});
    } catch {
      this.error.set('Could not record sale. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }
}
