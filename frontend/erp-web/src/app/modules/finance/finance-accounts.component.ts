import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CurrencyPipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent } from '../../shared/components/icon.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ToastService } from '../../core/toast/toast.service';
import { FinanceService, AccountDto } from './finance.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

@Component({
  selector: 'app-finance-accounts',
  standalone: true,
  imports: [FormsModule, CurrencyPipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent, OrgCurrencyPipe],
  templateUrl: './finance-accounts.component.html',
})
export class FinanceAccountsComponent implements OnInit {
  private readonly service = inject(FinanceService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  accounts = signal<AccountDto[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  showEditModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  editingId = signal<string | null>(null);

  form = { accountCode: '', name: '', type: 'Asset', description: '' };
  editForm = { accountCode: '', name: '', type: 'Asset', description: '' };

  typeOptions: SelectOption[] = [
    { value: 'Asset', label: 'Asset' },
    { value: 'Liability', label: 'Liability' },
    { value: 'Equity', label: 'Equity' },
    { value: 'Revenue', label: 'Revenue' },
    { value: 'Expense', label: 'Expense' },
  ];

  typeFilterOptions: SelectOption[] = [
    { value: '', label: 'All Types' },
    { value: 'Asset', label: 'Asset' },
    { value: 'Liability', label: 'Liability' },
    { value: 'Equity', label: 'Equity' },
    { value: 'Revenue', label: 'Revenue' },
    { value: 'Expense', label: 'Expense' },
  ];

  typeFilter = signal('');

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    const t = this.typeFilter();
    return this.accounts().filter(a =>
      (!t || a.type === t) &&
      (!q || a.accountCode.toLowerCase().includes(q) || a.name.toLowerCase().includes(q) || a.type.toLowerCase().includes(q))
    );
  });

  totalAccounts = computed(() => this.accounts().length);
  activeAccounts = computed(() => this.accounts().filter(a => a.isActive).length);
  totalAssets = computed(() => this.accounts().filter(a => a.type === 'Asset').reduce((s, a) => s + a.balance, 0));
  totalLiabilities = computed(() => this.accounts().filter(a => a.type === 'Liability').reduce((s, a) => s + a.balance, 0));

  async ngOnInit() {
    this.accounts.set(await this.service.getAccounts());
    this.loading.set(false);
  }

  openCreate() {
    this.form = { accountCode: '', name: '', type: 'Asset', description: '' };
    this.modalError.set('');
    this.showModal.set(true);
  }

  async saveCreate() {
    if (!this.form.accountCode.trim()) { this.modalError.set('Account code is required.'); return; }
    if (!this.form.name.trim()) { this.modalError.set('Name is required.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.createAccount({
        accountCode: this.form.accountCode,
        name: this.form.name,
        type: this.form.type,
        description: this.form.description || null,
      });
      this.accounts.set(await this.service.getAccounts());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create account.'); }
    this.saving.set(false);
  }

  openEdit(a: AccountDto) {
    this.editingId.set(a.id);
    this.editForm = { accountCode: a.accountCode, name: a.name, type: a.type, description: a.description ?? '' };
    this.modalError.set('');
    this.showEditModal.set(true);
  }

  async saveEdit() {
    if (!this.editForm.accountCode.trim()) { this.modalError.set('Account code is required.'); return; }
    if (!this.editForm.name.trim()) { this.modalError.set('Name is required.'); return; }
    const id = this.editingId();
    if (!id) return;
    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.updateAccount(id, {
        accountCode: this.editForm.accountCode,
        name: this.editForm.name,
        type: this.editForm.type,
        description: this.editForm.description || null,
      });
      this.accounts.set(await this.service.getAccounts());
      this.showEditModal.set(false);
    } catch { this.modalError.set('Failed to update account.'); }
    this.saving.set(false);
  }

  async toggle(a: AccountDto) {
    this.actingId.set(a.id);
    try {
      await this.service.toggleAccount(a.id);
      this.accounts.set(await this.service.getAccounts());
    } catch { this.toast.error('Failed to toggle account.'); }
    this.actingId.set(null);
  }

  tone(type: string): BadgeTone {
    if (type === 'Asset') return 'success';
    if (type === 'Liability') return 'danger';
    if (type === 'Equity') return 'primary';
    if (type === 'Revenue') return 'success';
    if (type === 'Expense') return 'warning';
    return 'neutral';
  }
}
