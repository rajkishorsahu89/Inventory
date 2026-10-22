import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DecimalPipe, DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { CardComponent } from '../../shared/components/card.component';
import { SalesService, Customer, CustomerStatement } from './sales.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
@Component({
  selector: 'app-sales-customer-statement',
  standalone: true,
  imports: [FormsModule, DecimalPipe, DatePipe, PageHeaderComponent, ButtonComponent,
    SelectComponent, BadgeComponent, SkeletonComponent, CardComponent, OrgCurrencyPipe],
  templateUrl: './sales-customer-statement.component.html',
})
export class SalesCustomerStatementComponent implements OnInit {
  private readonly service = inject(SalesService);

  customers = signal<Customer[]>([]);
  selectedCustomerId = signal('');
  statement = signal<CustomerStatement | null>(null);
  loading = signal(true);
  loadingStatement = signal(false);
  error = signal('');

  customerOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select customer —' },
    ...this.customers().map(c => ({ value: c.id, label: c.name })),
  ]);

  async ngOnInit() {
    this.loading.set(true);
    try { this.customers.set(await this.service.getCustomers()); }
    finally { this.loading.set(false); }
  }

  async loadStatement() {
    const id = this.selectedCustomerId();
    if (!id) return;
    this.loadingStatement.set(true);
    this.error.set('');
    this.statement.set(null);
    try { this.statement.set(await this.service.getCustomerStatement(id)); }
    catch { this.error.set('Failed to load statement.'); }
    finally { this.loadingStatement.set(false); }
  }

  statusTone(s: string): BadgeTone {
    if (s === 'Paid') return 'success';
    if (s === 'Overdue') return 'danger';
    return 'warning';
  }
}
