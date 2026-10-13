import { Component, OnInit, inject, signal, computed, HostListener, ElementRef } from '@angular/core';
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

  readonly paymentOptions = PAYMENT_OPTIONS;

  // Product catalog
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

  // Customer lookup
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

  // New line form
  newLine = { productId: undefined as string | undefined, productCode: '', productName: '', quantity: 1, unitPrice: 0, discountPct: 0 };

  // Sale details
  customerName = '';
  customerPhone = '';
  customerAddress = '';

  private _discountAmount = signal(0);
  get discountAmount(): number { return this._discountAmount(); }
  set discountAmount(v: number) { this._discountAmount.set(Number(v) || 0); }

  private _taxPct = signal(0);
  get taxPct(): number { return this._taxPct(); }
  set taxPct(v: number) { this._taxPct.set(Number(v) || 0); }

  paymentMethodStr = signal('Cash');
  get paymentValue(): string { return this.paymentMethodStr(); }
  set paymentValue(v: string) { this.paymentMethodStr.set(v); }
  notes = '';

  subTotal = computed(() => this.cart().reduce((s, l) => s + l.quantity * l.unitPrice * (1 - l.discountPct / 100), 0));
  taxAmount = computed(() => (this.subTotal() - this._discountAmount()) * (this._taxPct() / 100));
  grandTotal = computed(() => this.subTotal() - this._discountAmount() + this.taxAmount());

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

  @HostListener('document:click', ['$event'])
  onDocClick(e: MouseEvent): void {
    if (!this.elRef.nativeElement.contains(e.target)) {
      this.showProductDropdown.set(false);
    }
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
    this.notes = '';
    this.error.set('');
    this.success.set('');
    this.newLine = { productId: undefined, productCode: '', productName: '', quantity: 1, unitPrice: 0, discountPct: 0 };
    this.productSearch.set('');
    this.customerSearch.set('');
  }

  async completeSale(): Promise<void> {
    if (this.cart().length === 0) {
      this.error.set('Add at least one item.');
      return;
    }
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

      this.success.set(`Sale recorded — receipt #${result.id.substring(0, 8).toUpperCase()}`);
      this.toast.success('Sale completed!');
      this.clearCart();
      // Refresh customer list so the just-saved customer appears in future autocomplete
      this.posService.getCustomers().then(c => this.customers.set(c)).catch(() => {});
    } catch {
      this.error.set('Could not record sale. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }
}
