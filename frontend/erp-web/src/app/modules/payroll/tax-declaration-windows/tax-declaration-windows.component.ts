import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { TaxDeclarationWindow, TaxDeclarationWindowService } from './tax-declaration-window.service';
import { financialYearDisplay } from '../tax-slabs/tax-slab.service';

const CURRENT_FY_YEAR = (() => {
  const now = new Date();
  return now.getMonth() >= 3 ? now.getFullYear() : now.getFullYear() - 1;
})();

function toDateInput(d: Date): string {
  return d.toISOString().substring(0, 10);
}

@Component({
  selector: 'app-tax-declaration-windows',
  standalone: true,
  imports: [DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, InputComponent, ModalComponent, PageHeaderComponent, SelectComponent, SkeletonComponent],
  templateUrl: './tax-declaration-windows.component.html',
})
export class TaxDeclarationWindowsComponent implements OnInit {
  private readonly service = inject(TaxDeclarationWindowService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Tax' }, { label: 'Declaration Windows' }];

  windows = signal<TaxDeclarationWindow[]>([]);
  loading = signal(true);
  acting = signal<string | null>(null);

  // --- Open form ---
  selectedFyYear = String(CURRENT_FY_YEAR + 1);
  readonly fyOptions: SelectOption[] = [
    CURRENT_FY_YEAR,
    CURRENT_FY_YEAR + 1,
    CURRENT_FY_YEAR + 2,
  ].map((y) => ({ value: String(y), label: `FY ${financialYearDisplay(y)}` }));

  openStartDate = toDateInput(new Date());
  openEndDate = toDateInput(new Date(Date.now() + 30 * 86400000));

  // --- Edit modal ---
  editingWindow = signal<TaxDeclarationWindow | null>(null);
  editStartDate = '';
  editEndDate = '';

  // --- Close confirm modal ---
  confirmCloseWindow = signal<TaxDeclarationWindow | null>(null);

  fyLabel(year: number): string {
    return `FY ${financialYearDisplay(year)}`;
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.windows.set(await this.service.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  async openWindow(): Promise<void> {
    if (!this.openStartDate || !this.openEndDate) {
      this.toast.error('Please select a start and end date.');
      return;
    }
    this.acting.set('open');
    try {
      await this.service.open(Number(this.selectedFyYear), this.openStartDate, this.openEndDate);
      this.toast.success(`Declaration window scheduled for FY ${financialYearDisplay(Number(this.selectedFyYear))}. Notifications sent to all active employees.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not open the declaration window. A window may already be active for that financial year.');
    } finally {
      this.acting.set(null);
    }
  }

  openEditModal(w: TaxDeclarationWindow): void {
    this.editStartDate = toDateInput(new Date(w.startsAt));
    this.editEndDate = toDateInput(new Date(w.endsAt));
    this.editingWindow.set(w);
  }

  async saveEdit(): Promise<void> {
    const w = this.editingWindow();
    if (!w || !this.editStartDate || !this.editEndDate) return;
    this.acting.set('edit');
    try {
      await this.service.update(w.id, w.financialYearStartYear, this.editStartDate, this.editEndDate);
      this.toast.success('Window schedule updated. Notifications sent to all active employees about the new closing date.');
      this.editingWindow.set(null);
      await this.refresh();
    } catch {
      this.toast.error('Could not update the declaration window.');
    } finally {
      this.acting.set(null);
    }
  }

  async confirmClose(): Promise<void> {
    const w = this.confirmCloseWindow();
    if (!w) return;
    this.acting.set(w.id);
    try {
      await this.service.close(w.id);
      this.toast.success('Declaration window closed.');
      this.confirmCloseWindow.set(null);
      await this.refresh();
    } catch {
      this.toast.error('Could not close this declaration window.');
    } finally {
      this.acting.set(null);
    }
  }
}
