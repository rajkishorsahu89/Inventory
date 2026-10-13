import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { PosSaleDetailDto, PosSaleSummaryDto, PosService } from './pos.service';

const PAYMENT_TONES: Record<string, BadgeTone> = {
  Cash: 'success',
  Card: 'primary',
  UPI: 'primary',
  NetBanking: 'neutral',
};

const MONTH_OPTIONS: SelectOption[] = [
  { value: '', label: 'All months' },
  ...['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec']
    .map((m, i) => ({ value: String(i + 1), label: m })),
];

@Component({
  selector: 'app-pos-history',
  standalone: true,
  imports: [
    DatePipe, DecimalPipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SelectComponent,
    SkeletonComponent, TableToolbarComponent,
  ],
  templateUrl: './pos-history.component.html',
})
export class PosHistoryComponent implements OnInit {
  private readonly posService = inject(PosService);
  private readonly toast = inject(ToastService);

  readonly monthOptions = MONTH_OPTIONS;

  sales = signal<PosSaleSummaryDto[]>([]);
  loading = signal(true);
  search = signal('');

  filterMonthStr = signal('');
  get filterMonth(): string { return this.filterMonthStr(); }
  set filterMonth(v: string) { this.filterMonthStr.set(v); }

  filteredSales = computed(() => {
    const term = this.search().toLowerCase();
    const month = Number(this.filterMonthStr()) || 0;
    return this.sales().filter((s) => {
      if (month && new Date(s.saleDate).getMonth() + 1 !== month) return false;
      if (!term) return true;
      return `${s.receiptNumber} ${s.customerName ?? ''} ${s.paymentMethod}`.toLowerCase().includes(term);
    });
  });

  // Detail modal
  detail = signal<PosSaleDetailDto | null>(null);
  loadingDetail = signal(false);
  showDetail = signal(false);

  // Void confirmation
  voidingId = signal<string | null>(null);
  voidSaving = signal(false);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.sales.set(await this.posService.getSales());
    } finally {
      this.loading.set(false);
    }
  }

  async openDetail(sale: PosSaleSummaryDto): Promise<void> {
    this.showDetail.set(true);
    this.loadingDetail.set(true);
    try {
      this.detail.set(await this.posService.getSale(sale.id));
    } finally {
      this.loadingDetail.set(false);
    }
  }

  async voidSale(): Promise<void> {
    const id = this.voidingId();
    if (!id) return;
    this.voidSaving.set(true);
    try {
      await this.posService.voidSale(id);
      this.voidingId.set(null);
      this.showDetail.set(false);
      await this.refresh();
      this.toast.info('Sale voided.');
    } catch {
      this.toast.error('Could not void sale.');
    } finally {
      this.voidSaving.set(false);
    }
  }

  paymentTone(method: string): BadgeTone {
    return PAYMENT_TONES[method] ?? 'neutral';
  }

  statusTone(status: string): BadgeTone {
    return status === 'Completed' ? 'success' : 'danger';
  }

  monthFilterOptions(): SelectOption[] {
    return MONTH_OPTIONS;
  }
}
