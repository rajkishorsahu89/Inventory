import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SalesService, CreditNote, CustomerInvoice, CreateCreditNoteRequest } from './sales.service';
import { CardComponent } from '../../shared/components/card.component';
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
  selector: 'app-sales-credit-notes',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, CurrencyPipe, CardComponent, StatCardComponent, TableToolbarComponent, BadgeComponent, ButtonComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, InputComponent, OrgCurrencyPipe],
  templateUrl: './sales-credit-notes.component.html',
})
export class SalesCreditNotesComponent implements OnInit {
  private readonly svc = inject(SalesService);

  notes = signal<CreditNote[]>([]);
  invoices = signal<CustomerInvoice[]>([]);
  loading = signal(true);
  search = signal('');
  showModal = signal(false);
  saving = signal(false);
  actingId = signal<string | null>(null);
  error = signal<string | null>(null);
  confirmApprove = signal<CreditNote | null>(null);

  form = { invoiceId: '', creditNoteDate: '', amount: 0, reason: '' };

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.notes().filter(n =>
      n.creditNoteNumber.toLowerCase().includes(q) ||
      n.customerName.toLowerCase().includes(q) ||
      n.invoiceNumber.toLowerCase().includes(q));
  });

  draftCount = computed(() => this.notes().filter(n => n.status === 'Draft').length);
  approvedCount = computed(() => this.notes().filter(n => n.status === 'Approved').length);
  totalAmount = computed(() => this.notes().reduce((s, n) => s + n.amount, 0));

  invoiceOptions = computed(() => this.invoices().map(i => ({ id: i.id, label: `${i.invoiceNumber} – ${i.customerName}` })));

  async ngOnInit() {
    await Promise.all([this.load(), this.loadInvoices()]);
    this.loading.set(false);
  }

  private async load() {
    this.notes.set(await this.svc.getCreditNotes());
  }

  private async loadInvoices() {
    this.invoices.set(await this.svc.getInvoices());
  }

  openModal() {
    this.form = { invoiceId: '', creditNoteDate: new Date().toISOString().slice(0, 10), amount: 0, reason: '' };
    this.error.set(null);
    this.showModal.set(true);
  }

  async save() {
    if (!this.form.invoiceId || !this.form.reason || this.form.amount <= 0) {
      this.error.set('Invoice, reason and a positive amount are required.');
      return;
    }
    this.saving.set(true);
    try {
      const r: CreateCreditNoteRequest = { invoiceId: this.form.invoiceId, creditNoteDate: this.form.creditNoteDate, amount: this.form.amount, reason: this.form.reason };
      await this.svc.createCreditNote(r);
      await this.load();
      this.showModal.set(false);
    } catch { this.error.set('Failed to create credit note.'); }
    finally { this.saving.set(false); }
  }

  openApproveConfirm(n: CreditNote) {
    this.confirmApprove.set(n);
  }

  async confirmAndApprove() {
    const n = this.confirmApprove();
    if (!n) return;
    this.confirmApprove.set(null);
    this.actingId.set(n.id);
    try { await this.svc.approveCreditNote(n.id); await this.load(); }
    finally { this.actingId.set(null); }
  }

  tone(status: string): BadgeTone {
    if (status === 'Approved') return 'success';
    return 'neutral';
  }
}
