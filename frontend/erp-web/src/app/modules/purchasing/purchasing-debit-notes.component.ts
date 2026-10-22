import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PurchasingService, DebitNote, SupplierInvoice, CreateDebitNoteRequest } from './purchasing.service';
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
  selector: 'app-purchasing-debit-notes',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, CurrencyPipe, StatCardComponent, TableToolbarComponent, BadgeComponent, ButtonComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, InputComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-debit-notes.component.html',
})
export class PurchasingDebitNotesComponent implements OnInit {
  private readonly svc = inject(PurchasingService);

  notes = signal<DebitNote[]>([]);
  invoices = signal<SupplierInvoice[]>([]);
  loading = signal(true);
  search = signal('');
  showModal = signal(false);
  saving = signal(false);
  actingId = signal<string | null>(null);
  error = signal<string | null>(null);

  form = { invoiceId: '', supplierName: '', debitNoteDate: '', amount: 0, reason: '' };

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.notes().filter(n =>
      n.debitNoteNumber.toLowerCase().includes(q) ||
      n.supplierName.toLowerCase().includes(q));
  });

  draftCount = computed(() => this.notes().filter(n => n.status === 'Draft').length);
  approvedCount = computed(() => this.notes().filter(n => n.status === 'Approved').length);
  totalAmount = computed(() => this.notes().reduce((s, n) => s + n.amount, 0));

  invoiceOptions = computed(() => this.invoices().map(i => ({ id: i.id, label: `${i.invoiceNumber} – ${i.supplierName}` })));

  async ngOnInit() {
    await Promise.all([this.load(), this.loadInvoices()]);
    this.loading.set(false);
  }

  private async load() { this.notes.set(await this.svc.getDebitNotes()); }
  private async loadInvoices() { this.invoices.set(await this.svc.getInvoices()); }

  openModal() {
    this.form = { invoiceId: '', supplierName: '', debitNoteDate: new Date().toISOString().slice(0, 10), amount: 0, reason: '' };
    this.error.set(null);
    this.showModal.set(true);
  }

  async save() {
    if (!this.form.supplierName || !this.form.reason || this.form.amount <= 0) {
      this.error.set('Supplier name, reason and a positive amount are required.');
      return;
    }
    this.saving.set(true);
    try {
      const r: CreateDebitNoteRequest = { invoiceId: this.form.invoiceId || null, supplierName: this.form.supplierName, debitNoteDate: this.form.debitNoteDate, amount: this.form.amount, reason: this.form.reason };
      await this.svc.createDebitNote(r);
      await this.load();
      this.showModal.set(false);
    } catch { this.error.set('Failed to create debit note.'); }
    finally { this.saving.set(false); }
  }

  async approve(id: string) {
    this.actingId.set(id);
    try { await this.svc.approveDebitNote(id); await this.load(); }
    finally { this.actingId.set(null); }
  }

  tone(status: string): BadgeTone { return status === 'Approved' ? 'success' : 'neutral'; }
}
