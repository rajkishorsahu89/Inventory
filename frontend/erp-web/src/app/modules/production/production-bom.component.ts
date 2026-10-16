import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';
import { ProductionService, Bom, CreateBomLineRequest } from './production.service';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';

@Component({
  selector: 'app-production-bom',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './production-bom.component.html',
})
export class ProductionBomComponent implements OnInit {
  private readonly service = inject(ProductionService);
  private readonly toast = inject(ToastService);

  boms = signal<Bom[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');

  form = { productName: '', outputQty: 1, unit: 'pcs' };
  formLines: { componentName: string; qty: number; unit: string }[] = [];

  totalBoms = computed(() => this.boms().length);
  totalActive = computed(() => this.boms().filter(b => b.isActive).length);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.boms().filter(b =>
      !q || b.productName.toLowerCase().includes(q) || b.bomNumber.toLowerCase().includes(q)
    );
  });

  async ngOnInit() {
    this.boms.set(await this.service.getBoms());
    this.loading.set(false);
  }

  openCreate() {
    this.form = { productName: '', outputQty: 1, unit: 'pcs' };
    this.formLines = [{ componentName: '', qty: 1, unit: 'pcs' }];
    this.modalError.set('');
    this.showModal.set(true);
  }

  addLine() { this.formLines.push({ componentName: '', qty: 1, unit: 'pcs' }); }
  removeLine(i: number) { this.formLines.splice(i, 1); }

  async saveCreate() {
    if (!this.form.productName.trim()) { this.modalError.set('Product name is required.'); return; }
    if (this.formLines.length === 0 || this.formLines.some(l => !l.componentName.trim())) {
      this.modalError.set('All components must have a name.'); return;
    }
    this.saving.set(true);
    this.modalError.set('');
    try {
      const lines: CreateBomLineRequest[] = this.formLines.map(l => ({
        componentProductId: '00000000-0000-0000-0000-000000000000',
        componentName: l.componentName,
        qty: l.qty,
        unit: l.unit,
        notes: null,
      }));
      await this.service.createBom({
        productId: '00000000-0000-0000-0000-000000000000',
        productName: this.form.productName,
        outputQty: this.form.outputQty,
        unit: this.form.unit,
        lines,
      });
      this.boms.set(await this.service.getBoms());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create BOM.'); }
    this.saving.set(false);
  }

  async toggle(bom: Bom) {
    this.actingId.set(bom.id);
    try { await this.service.toggleBom(bom.id); this.boms.set(await this.service.getBoms()); }
    catch { this.toast.error('Failed to update BOM.'); }
    this.actingId.set(null);
  }

  toggleExpand(id: string) {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }

  tone(isActive: boolean): BadgeTone {
    return isActive ? 'success' : 'neutral';
  }
}
