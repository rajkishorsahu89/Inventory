import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe, LowerCasePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { exportToCsv } from '../../shared/utils/csv-export';
import { ToastService } from '../../core/toast/toast.service';
import { EntitledModulesStore } from '../../core/modules/entitled-modules.store';
import { ContractsService, ApprovalPolicy, ContractClause, ContractHistoryEntry, ContractSummary, ContractTemplate, CreateContractRequest, PartyItem, SalesOrderItem, SignRequest } from './contracts.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { SignatureEditorComponent } from '../../shared/components/signature-editor.component';
import { RichTextEditorComponent } from '../../shared/components/rich-text-editor.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';

@Component({
  selector: 'app-contracts',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, LowerCasePipe, DatePipe, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent, TableToolbarComponent, SignatureEditorComponent, RichTextEditorComponent, SelectComponent],
  templateUrl: './contracts.component.html',
})
export class ContractsComponent implements OnInit {
  private svc = inject(ContractsService);
  private toast = inject(ToastService);
  private router = inject(Router);
  private modulesStore = inject(EntitledModulesStore);

  readonly salesActive = computed(() => this.modulesStore.modules().some(m => m.code === 'SALES'));
  readonly hrActive = computed(() => this.modulesStore.modules().some(m => m.code === 'HR'));

  // "Create from Sales Order" modal
  fromSoOpen = signal(false);
  fromSoOrders = signal<SalesOrderItem[]>([]);
  fromSoOrderId = '';
  fromSoLoading = signal(false);
  fromSoCreating = signal(false);

  // "Create from Employee" modal
  fromEmpOpen = signal(false);
  fromEmpEmployees = signal<PartyItem[]>([]);
  fromEmpEmployeeId = '';
  fromEmpLoading = signal(false);
  fromEmpCreating = signal(false);

  readonly fromSoOptions = computed<SelectOption[]>(() => [
    { label: '— Select a Sales Order —', value: '' },
    ...this.fromSoOrders().map(o => ({ label: o.name, value: o.id })),
  ]);

  readonly fromEmpOptions = computed<SelectOption[]>(() => [
    { label: '— Select an Employee —', value: '' },
    ...this.fromEmpEmployees().map(e => ({ label: e.name, value: e.id })),
  ]);

  get fromSoHasSelection() { return !!this.fromSoOrderId; }
  get fromEmpHasSelection() { return !!this.fromEmpEmployeeId; }

  // Clause picker (insert into notes)
  clausePickerOpen = signal(false);
  clausePickerList = signal<ContractClause[]>([]);
  clausePickerLoading = signal(false);
  clausePickerSearch = '';

  readonly clausePickerFiltered = computed(() => {
    const q = this.clausePickerSearch.toLowerCase();
    return q
      ? this.clausePickerList().filter(c => c.title.toLowerCase().includes(q) || c.category.toLowerCase().includes(q))
      : this.clausePickerList();
  });

  async openClausePicker(): Promise<void> {
    this.clausePickerSearch = '';
    this.clausePickerOpen.set(true);
    if (this.clausePickerList().length) return; // already loaded
    this.clausePickerLoading.set(true);
    try { this.clausePickerList.set(await this.svc.getClauses()); }
    catch { this.toast.error('Could not load clause library.'); }
    finally { this.clausePickerLoading.set(false); }
  }

  insertClause(clause: ContractClause): void {
    const existing = this.form.notes ?? '';
    const sep = existing.trim() ? '\n\n' : '';
    this.form.notes = existing + sep + `<p><strong>${clause.title}</strong></p>\n${clause.content}`;
    this.clausePickerOpen.set(false);
  }
  contracts = signal<ContractSummary[]>([]);
  loading = signal(true);
  search = signal('');
  statusFilter = signal('all');
  showModal = false;
  saving = signal(false);
  parties = signal<PartyItem[]>([]);
  partySearch = signal('');
  partyDropdownOpen = signal(false);

  readonly filteredParties = computed(() => {
    const q = this.partySearch().toLowerCase();
    return q ? this.parties().filter(p => p.name.toLowerCase().includes(q)) : this.parties();
  });

  readonly PAGE_SIZE = 10;
  page = signal(1);

  readonly filtered = computed(() => {
    const q = this.search().toLowerCase().trim();
    const status = this.statusFilter();
    return this.contracts().filter(c => {
      if (status !== 'all' && c.status !== status) return false;
      if (!q) return true;
      return c.title.toLowerCase().includes(q) ||
             c.partyName.toLowerCase().includes(q) ||
             c.contractNumber.toLowerCase().includes(q);
    });
  });

  readonly totalPages = computed(() => Math.max(1, Math.ceil(this.filtered().length / this.PAGE_SIZE)));
  readonly paged = computed(() => {
    const p = Math.min(this.page(), this.totalPages());
    const start = (p - 1) * this.PAGE_SIZE;
    return this.filtered().slice(start, start + this.PAGE_SIZE);
  });

  readonly contractTypes = computed(() => [...new Set(this.contracts().map(c => c.contractType))].sort());

  setSearch(v: string) { this.search.set(v); this.page.set(1); }
  setStatusFilter(v: string) { this.statusFilter.set(v); this.page.set(1); }
  pageEnd(): number { return Math.min(this.page() * this.PAGE_SIZE, this.filtered().length); }

  pageRange(): number[] {
    const total = this.totalPages();
    const cur = this.page();
    if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1);
    const pages: number[] = [1];
    if (cur > 3) pages.push(-1);
    for (let p = Math.max(2, cur - 1); p <= Math.min(total - 1, cur + 1); p++) pages.push(p);
    if (cur < total - 2) pages.push(-1);
    pages.push(total);
    return pages;
  }

  emailModalId = signal<string | null>(null);
  emailAddress = signal('');
  emailSending = signal(false);

  sendForSigModalId = signal<string | null>(null);
  sendForSigEmail = signal('');
  sendForSigSending = signal(false);

  confirmTerminateId = signal<string | null>(null);
  confirmDeleteId = signal<string | null>(null);
  acting = signal(false);

  signModalId = signal<string | null>(null);
  signMode = signal<'type' | 'upload'>('type');
  signName = signal('');
  signImageUrl = signal<string | null>(null);
  signImageEditing = signal(false);
  signing = signal(false);

  form: CreateContractRequest = {
    title: '', partyType: 'Customer', partyId: null, partyName: '',
    contractType: 'Service', startDate: '', endDate: null,
    value: 0, renewalAlertDays: 30, notes: null, lines: []
  };
  editId: string | null = null;
  attachmentFile = signal<File | null>(null);
  attachmentFileName = signal<string>('');
  existingAttachment = signal(false); // set when editing a contract that already has a PDF
  removingAttachment = signal(false);

  templates = signal<ContractTemplate[]>([]);
  selectedTemplateId = signal<string | null>(null);
  activeContractType = signal('Service');

  approvalPolicy = signal<ApprovalPolicy | null>(null);

  historyModalId = signal<string | null>(null);
  historyTitle = signal('');
  history = signal<ContractHistoryEntry[]>([]);
  historyLoading = signal(false);

  readonly templatesForType = computed(() =>
    this.templates().filter(t => t.contractType === this.activeContractType())
  );

  async ngOnInit() {
    await this.load();
    try { this.approvalPolicy.set(await this.svc.getApprovalPolicy()); } catch { /* non-critical */ }
  }

  async load() {
    this.loading.set(true);
    try {
      this.contracts.set(await this.svc.getAll());
    } finally { this.loading.set(false); }
  }

  async loadParties(type: string) {
    this.parties.set([]);
    this.partySearch.set('');
    this.partyDropdownOpen.set(false);
    if (type === 'Other') return; // free-text only
    try {
      const list = type === 'Customer' ? await this.svc.getCustomers()
        : type === 'Supplier'          ? await this.svc.getSuppliers()
        : type === 'Employee'          ? await this.svc.getEmployees()
        : [];
      this.parties.set(list);
    } catch { /* non-critical — user can still type manually */ }
  }

  onPartyTypeChange(type: string) {
    this.form.partyType = type;
    this.form.partyId = null;
    this.form.partyName = '';
    this.loadParties(type);
  }

  selectParty(p: PartyItem) {
    this.form.partyId = p.id;
    this.form.partyName = p.name;
    this.partySearch.set(p.name);
    this.partyDropdownOpen.set(false);
    // Auto-fill title for Employee contracts if still blank
    if (this.form.partyType === 'Employee' && !this.form.title.trim()) {
      this.form.title = `Employment Agreement – ${p.name}`;
    }
  }

  closePartyDropdown() {
    setTimeout(() => this.partyDropdownOpen.set(false), 150);
  }

  openNew() {
    this.editId = null;
    this.form = {
      title: '', partyType: 'Customer', partyId: null, partyName: '',
      contractType: 'Service', startDate: new Date().toISOString().slice(0, 10),
      endDate: null, value: 0, renewalAlertDays: 30, notes: null, lines: []
    };
    this.partySearch.set('');
    this.selectedTemplateId.set(null);
    this.activeContractType.set('Service');
    this.attachmentFile.set(null);
    this.attachmentFileName.set('');
    this.existingAttachment.set(false);
    this.loadParties('Customer');
    this.loadTemplates();
    this.showModal = true;
  }

  async loadTemplates() {
    try { this.templates.set(await this.svc.getAllTemplates()); } catch { /* non-critical */ }
  }

  onContractTypeChange(type: string) {
    this.form.contractType = type;
    this.activeContractType.set(type);
    this.selectedTemplateId.set(null);
  }

  applyTemplate(id: string) {
    const tpl = this.templates().find(t => t.id === id);
    if (!tpl) return;
    this.selectedTemplateId.set(id);
    this.form.renewalAlertDays = tpl.renewalAlertDays;
    this.form.value = tpl.defaultValue;
    if (tpl.defaultNotes) this.form.notes = tpl.defaultNotes;
    this.form.lines = tpl.lines.map(l => ({ description: l.description, qty: l.qty, unitPrice: l.unitPrice }));
  }

  async openEdit(c: ContractSummary) {
    this.selectedTemplateId.set(null);
    this.editId = c.id;
    this.attachmentFile.set(null);
    this.attachmentFileName.set('');
    this.existingAttachment.set(c.hasAttachment);
    // Seed from summary first so modal opens instantly
    this.form = {
      title: c.title, partyType: c.partyType, partyId: null, partyName: c.partyName,
      contractType: c.contractType, startDate: c.startDate.slice(0, 10),
      endDate: c.endDate ? c.endDate.slice(0, 10) : null,
      value: c.value, renewalAlertDays: 30, notes: null, lines: []
    };
    this.partySearch.set(c.partyName);
    this.loadParties(c.partyType);
    this.showModal = true;
    // Then enrich with full details (partyId, renewalAlertDays, notes, lines)
    try {
      const full = await this.svc.getById(c.id);
      this.form.partyId = full.partyId;
      this.form.renewalAlertDays = full.renewalAlertDays;
      this.form.notes = full.notes;
      this.form.lines = full.lines.map(l => ({ description: l.description, qty: l.qty, unitPrice: l.unitPrice }));
    } catch { /* non-critical — saves without partyId if fetch fails */ }
  }

  async save() {
    if (!this.form.title.trim()) {
      this.toast.error('Contract title is required.');
      return;
    }
    this.saving.set(true);
    try {
      let id: string;
      if (this.editId) {
        await this.svc.update(this.editId, this.form);
        id = this.editId;
      } else {
        const res = await this.svc.create(this.form);
        id = res.id;
      }
      if (this.attachmentFile()) {
        try { await this.svc.uploadAttachment(id, this.attachmentFile()!); }
        catch { this.toast.error('Contract saved but PDF upload failed.'); }
      }
      this.showModal = false;
      await this.load();
    } finally { this.saving.set(false); }
  }

  onAttachmentSelected(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    this.attachmentFile.set(file);
    this.attachmentFileName.set(file.name);
  }

  async doRemoveAttachment(): Promise<void> {
    const id = this.editId;
    if (!id) return;
    this.removingAttachment.set(true);
    try {
      await this.svc.removeAttachment(id);
      this.existingAttachment.set(false);
      this.toast.info('Attachment removed.');
      await this.load();
    } catch {
      this.toast.error('Could not remove attachment.');
    } finally {
      this.removingAttachment.set(false);
    }
  }

  sign(id: string): void {
    this.signName.set('');
    this.signImageUrl.set(null);
    this.signImageEditing.set(false);
    this.signMode.set('type');
    this.signModalId.set(id);
  }

  onSignImageUpload(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      this.signImageUrl.set(reader.result as string);
      this.signImageEditing.set(true);
    };
    reader.readAsDataURL(file);
  }

  onSignImageApplied(dataUrl: string): void {
    this.signImageUrl.set(dataUrl);
    this.signImageEditing.set(false);
  }

  async doSign(): Promise<void> {
    const id = this.signModalId();
    if (!id) return;
    this.signing.set(true);
    const payload: SignRequest = this.signMode() === 'type'
      ? { signatureType: 'text', signatureName: this.signName().trim(), signatureData: null }
      : { signatureType: 'image', signatureName: null, signatureData: this.signImageUrl() };
    try {
      await this.svc.sign(id, payload);
      this.toast.success('Contract signed.');
      this.signModalId.set(null);
      await this.load();
    } catch {
      this.toast.error('Could not sign contract.');
    } finally {
      this.signing.set(false);
    }
  }

  terminate(id: string): void {
    this.confirmTerminateId.set(id);
  }

  async doTerminate(): Promise<void> {
    const id = this.confirmTerminateId();
    if (!id) return;
    this.acting.set(true);
    try {
      await this.svc.terminate(id);
      this.toast.info('Contract terminated.');
      this.confirmTerminateId.set(null);
      await this.load();
    } catch {
      this.toast.error('Could not terminate contract.');
    } finally {
      this.acting.set(false);
    }
  }

  remove(id: string): void {
    this.confirmDeleteId.set(id);
  }

  async doRemove(): Promise<void> {
    const id = this.confirmDeleteId();
    if (!id) return;
    this.acting.set(true);
    try {
      await this.svc.delete(id);
      this.toast.success('Contract deleted.');
      this.confirmDeleteId.set(null);
      await this.load();
    } catch {
      this.toast.error('Could not delete contract.');
    } finally {
      this.acting.set(false);
    }
  }

  openSendForSig(id: string): void {
    this.sendForSigEmail.set('');
    this.sendForSigModalId.set(id);
  }

  async doSendForSig(): Promise<void> {
    const id = this.sendForSigModalId();
    const email = this.sendForSigEmail().trim();
    if (!id || !email) return;
    this.sendForSigSending.set(true);
    try {
      await this.svc.sendForSignature(id, email);
      this.toast.success('Signing link sent to ' + email);
      this.sendForSigModalId.set(null);
      await this.load();
    } catch {
      this.toast.error('Failed to send signing link.');
    } finally {
      this.sendForSigSending.set(false);
    }
  }

  formatCompact(v: number): string {
    if (v >= 1_00_00_000) return '₹' + (v / 1_00_00_000).toFixed(2).replace(/\.?0+$/, '') + ' Cr';
    if (v >= 1_00_000)    return '₹' + (v / 1_00_000).toFixed(2).replace(/\.?0+$/, '') + ' L';
    if (v >= 1_000)       return '₹' + (v / 1_000).toFixed(1).replace(/\.?0+$/, '') + 'K';
    return '₹' + v.toLocaleString('en-IN', { maximumFractionDigits: 2 });
  }

  async openHistory(c: ContractSummary): Promise<void> {
    this.historyTitle.set(c.title);
    this.history.set([]);
    this.historyLoading.set(true);
    this.historyModalId.set(c.id);
    try {
      const h = await this.svc.getHistory(c.id); this.history.set([...h].reverse());
    } catch {
      this.toast.error('Could not load contract history.');
    } finally {
      this.historyLoading.set(false);
    }
  }

  historyEventIcon(type: string): string {
    const map: Record<string, string> = {
      Created: '📄', SubmittedForApproval: '📤', Approved: '✅',
      Rejected: '❌', SignedByOrg: '✍️', SignedByParty: '🤝',
      Terminated: '🚫', Renewed: '🔄',
    };
    return map[type] ?? '•';
  }

  approvalRequiredFor(c: ContractSummary): boolean {
    const p = this.approvalPolicy();
    if (!p || !p.isEnabled) return false;
    if (p.requireAboveValue !== null && c.value < p.requireAboveValue) return false;
    return true;
  }

  statusLabel(s: string): string {
    return s === 'PendingSignature' ? 'Pending Signature'
      : s === 'PendingApproval' ? 'Pending Approval'
      : s;
  }

  statusClass(s: string) {
    return s === 'Active' ? 'text-success'
      : s === 'Draft' ? 'text-fg-muted'
      : s === 'Terminated' ? 'text-danger'
      : s === 'PendingSignature' ? 'text-warning'
      : s === 'PendingApproval' ? 'text-primary'
      : 'text-fg-muted';
  }

  async submitForApproval(id: string): Promise<void> {
    try {
      await this.svc.submitForApproval(id);
      this.toast.success('Submitted for approval.');
      await this.load();
    } catch {
      this.toast.error('Could not submit for approval.');
    }
  }

  downloadPdf(id: string): void {
    this.svc.downloadPdf(id);
  }

  openEmailModal(id: string): void {
    this.emailAddress.set('');
    this.emailModalId.set(id);
  }

  async sendEmail(): Promise<void> {
    const id = this.emailModalId();
    const email = this.emailAddress().trim();
    if (!id || !email) return;
    this.emailSending.set(true);
    try {
      await this.svc.sendEmail(id, email);
      this.toast.success('Contract emailed successfully.');
      this.emailModalId.set(null);
    } catch {
      this.toast.error('Failed to send email.');
    } finally {
      this.emailSending.set(false);
    }
  }

  async openFromSo(): Promise<void> {
    this.fromSoOrderId = '';
    this.fromSoOrders.set([]);
    this.fromSoOpen.set(true);
    this.fromSoLoading.set(true);
    try { this.fromSoOrders.set(await this.svc.getSalesOrders()); }
    catch { this.toast.error('Could not load sales orders.'); }
    finally { this.fromSoLoading.set(false); }
  }

  async doFromSo(): Promise<void> {
    if (!this.fromSoOrderId) return;
    this.fromSoCreating.set(true);
    try {
      const res = await this.svc.createFromSalesOrder(this.fromSoOrderId);
      this.fromSoOpen.set(false);
      this.router.navigate(['/contracts', res.id]);
    } catch { this.toast.error('Could not create contract from sales order.'); }
    finally { this.fromSoCreating.set(false); }
  }

  async openFromEmp(): Promise<void> {
    this.fromEmpEmployeeId = '';
    this.fromEmpEmployees.set([]);
    this.fromEmpOpen.set(true);
    this.fromEmpLoading.set(true);
    try { this.fromEmpEmployees.set(await this.svc.getEmployees()); }
    catch { this.toast.error('Could not load employees.'); }
    finally { this.fromEmpLoading.set(false); }
  }

  async doFromEmp(): Promise<void> {
    if (!this.fromEmpEmployeeId) return;
    this.fromEmpCreating.set(true);
    try {
      const res = await this.svc.createFromEmployee(this.fromEmpEmployeeId);
      this.fromEmpOpen.set(false);
      this.router.navigate(['/contracts', res.id]);
    } catch { this.toast.error('Could not create contract from employee.'); }
    finally { this.fromEmpCreating.set(false); }
  }

  exportCsv(): void {
    exportToCsv('contracts.csv', this.filtered().map(c => ({
      'Contract #': c.contractNumber,
      Title: c.title,
      Party: c.partyName,
      Type: c.contractType,
      'Start Date': c.startDate.slice(0, 10),
      'End Date': c.endDate ? c.endDate.slice(0, 10) : '',
      Value: c.value,
      Status: c.status,
    })));
  }
}
