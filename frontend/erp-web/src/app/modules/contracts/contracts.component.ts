import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ContractsService, ContractSummary, CreateContractRequest } from './contracts.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';

@Component({
  selector: 'app-contracts',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent],
  templateUrl: './contracts.component.html',
})
export class ContractsComponent implements OnInit {
  private svc = inject(ContractsService);
  contracts = signal<ContractSummary[]>([]);
  filtered = signal<ContractSummary[]>([]);
  loading = signal(true);
  search = '';
  showModal = false;
  saving = signal(false);

  form: CreateContractRequest = {
    title: '', partyType: 'Customer', partyId: null, partyName: '',
    contractType: 'Service', startDate: '', endDate: null,
    value: 0, renewalAlertDays: 30, notes: null, lines: []
  };
  editId: string | null = null;

  async ngOnInit() {
    await this.load();
  }

  async load() {
    this.loading.set(true);
    try {
      this.contracts.set(await this.svc.getAll());
      this.applyFilter();
    } finally { this.loading.set(false); }
  }

  applyFilter() {
    const q = this.search.toLowerCase();
    this.filtered.set(q
      ? this.contracts().filter(c =>
          c.title.toLowerCase().includes(q) ||
          c.partyName.toLowerCase().includes(q) ||
          c.contractNumber.toLowerCase().includes(q))
      : [...this.contracts()]);
  }

  openNew() {
    this.editId = null;
    this.form = {
      title: '', partyType: 'Customer', partyId: null, partyName: '',
      contractType: 'Service', startDate: new Date().toISOString().slice(0, 10),
      endDate: null, value: 0, renewalAlertDays: 30, notes: null, lines: []
    };
    this.showModal = true;
  }

  openEdit(c: ContractSummary) {
    this.editId = c.id;
    this.form = {
      title: c.title, partyType: c.partyType, partyId: null, partyName: c.partyName,
      contractType: c.contractType, startDate: c.startDate.slice(0, 10),
      endDate: c.endDate ? c.endDate.slice(0, 10) : null,
      value: c.value, renewalAlertDays: 30, notes: null, lines: []
    };
    this.showModal = true;
  }

  async save() {
    this.saving.set(true);
    try {
      if (this.editId) await this.svc.update(this.editId, this.form);
      else await this.svc.create(this.form);
      this.showModal = false;
      await this.load();
    } finally { this.saving.set(false); }
  }

  async sign(id: string) {
    await this.svc.sign(id);
    await this.load();
  }

  async terminate(id: string) {
    if (confirm('Terminate this contract?')) {
      await this.svc.terminate(id);
      await this.load();
    }
  }

  async remove(id: string) {
    if (confirm('Delete this contract?')) {
      await this.svc.delete(id);
      await this.load();
    }
  }

  statusClass(s: string) {
    return s === 'Active' ? 'text-success' : s === 'Draft' ? 'text-fg-muted' : s === 'Terminated' ? 'text-danger' : 'text-warning';
  }
}
