import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { currentFinancialYearStartYear, financialYearDisplay } from '../tax-slabs/tax-slab.service';
import { ProofUploadWindow, ProofUploadWindowService } from './proof-upload-window.service';

@Component({
  selector: 'app-proof-upload-windows',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './proof-upload-windows.component.html',
})
export class ProofUploadWindowsComponent implements OnInit {
  private readonly service = inject(ProofUploadWindowService);

  loading = signal(true);
  windows = signal<ProofUploadWindow[]>([]);
  saving = signal(false);
  error = signal('');

  readonly fyOptions = [
    currentFinancialYearStartYear() - 1,
    currentFinancialYearStartYear(),
    currentFinancialYearStartYear() + 1,
  ].map(y => ({ value: y, label: financialYearDisplay(y) }));

  openFy = this.fyOptions[1].value;
  openStartDate = this.toDateInput(new Date());
  openEndDate = this.toDateInput(new Date(Date.now() + 30 * 86400000));

  editingWindow = signal<ProofUploadWindow | null>(null);
  editStartDate = '';
  editEndDate = '';

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.windows.set(await this.service.getAll());
    } catch {
      this.error.set('Could not load proof upload windows.');
    } finally {
      this.loading.set(false);
    }
  }

  fyLabel(year: number): string {
    return financialYearDisplay(year);
  }

  windowTone(w: ProofUploadWindow): BadgeTone {
    if (w.closedAt) return 'neutral';
    const now = new Date();
    const starts = new Date(w.startsAt);
    if (starts > now) return 'warning';
    return 'success';
  }

  windowStatus(w: ProofUploadWindow): string {
    if (w.closedAt) return 'Closed';
    const now = new Date();
    if (new Date(w.startsAt) > now) return 'Scheduled';
    if (new Date(w.endsAt) < now) return 'Expired';
    return 'Open';
  }

  async openWindow(): Promise<void> {
    this.error.set('');
    this.saving.set(true);
    try {
      await this.service.open(this.openFy, new Date(this.openStartDate).toISOString(), new Date(this.openEndDate).toISOString());
      this.windows.set(await this.service.getAll());
    } catch (e: unknown) {
      const msg = (e as { error?: { error?: string } })?.error?.error;
      this.error.set(msg ?? 'Could not open the window.');
    } finally {
      this.saving.set(false);
    }
  }

  openEditModal(w: ProofUploadWindow): void {
    this.editStartDate = w.startsAt.substring(0, 10);
    this.editEndDate = w.endsAt.substring(0, 10);
    this.editingWindow.set(w);
  }

  async saveEdit(): Promise<void> {
    const w = this.editingWindow();
    if (!w) return;
    this.error.set('');
    this.saving.set(true);
    try {
      await this.service.update(w.id, w.financialYearStartYear, new Date(this.editStartDate).toISOString(), new Date(this.editEndDate).toISOString());
      this.windows.set(await this.service.getAll());
      this.editingWindow.set(null);
    } catch (e: unknown) {
      const msg = (e as { error?: { error?: string } })?.error?.error;
      this.error.set(msg ?? 'Could not update the window.');
    } finally {
      this.saving.set(false);
    }
  }

  async closeWindow(w: ProofUploadWindow): Promise<void> {
    this.saving.set(true);
    try {
      await this.service.close(w.id);
      this.windows.set(await this.service.getAll());
    } catch {
      this.error.set('Could not close the window.');
    } finally {
      this.saving.set(false);
    }
  }

  private toDateInput(d: Date): string {
    return d.toISOString().substring(0, 10);
  }
}
