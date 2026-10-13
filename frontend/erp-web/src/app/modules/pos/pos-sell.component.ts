import { Component, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { ToastService } from '../../core/toast/toast.service';
import { CreatePosSaleLineRequest, PosService } from './pos.service';

interface CartLine {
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
export class PosSellComponent {
  private readonly posService = inject(PosService);
  private readonly toast = inject(ToastService);

  readonly paymentOptions = PAYMENT_OPTIONS;

  cart = signal<CartLine[]>([]);
  saving = signal(false);
  error = signal('');
  success = signal('');

  // New line form
  newLine = { productCode: '', productName: '', quantity: 1, unitPrice: 0, discountPct: 0 };

  // Sale details
  customerName = '';
  customerPhone = '';
  discountAmount = 0;
  taxPct = 0;
  paymentMethod = 'Cash';
  paymentMethodStr = signal('Cash');
  get paymentValue(): string { return this.paymentMethodStr(); }
  set paymentValue(v: string) { this.paymentMethodStr.set(v); }
  notes = '';

  subTotal = computed(() => this.cart().reduce((s, l) => s + l.quantity * l.unitPrice * (1 - l.discountPct / 100), 0));
  taxAmount = computed(() => (this.subTotal() - this.discountAmount) * (this.taxPct / 100));
  grandTotal = computed(() => this.subTotal() - this.discountAmount + this.taxAmount());

  addLine(): void {
    if (!this.newLine.productName.trim() || this.newLine.unitPrice <= 0) {
      this.error.set('Product name and unit price are required.');
      return;
    }
    this.error.set('');
    this.cart.update((c) => [...c, {
      productCode: this.newLine.productCode.trim() || `ITEM-${c.length + 1}`,
      productName: this.newLine.productName.trim(),
      quantity: this.newLine.quantity || 1,
      unitPrice: this.newLine.unitPrice,
      discountPct: this.newLine.discountPct || 0,
    }]);
    this.newLine = { productCode: '', productName: '', quantity: 1, unitPrice: 0, discountPct: 0 };
  }

  removeLine(index: number): void {
    this.cart.update((c) => c.filter((_, i) => i !== index));
  }

  clearCart(): void {
    this.cart.set([]);
    this.customerName = '';
    this.customerPhone = '';
    this.discountAmount = 0;
    this.taxPct = 0;
    this.notes = '';
    this.error.set('');
    this.success.set('');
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
        discountAmount: this.discountAmount,
        taxAmount: this.taxAmount(),
        paymentMethod: this.paymentMethodStr(),
        notes: this.notes.trim() || null,
        lines,
      });

      this.success.set(`Sale recorded — receipt #${result.id.substring(0, 8).toUpperCase()}`);
      this.toast.success('Sale completed!');
      this.clearCart();
    } catch {
      this.error.set('Could not record sale. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }
}
