import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ToastService } from '../../core/toast/toast.service';
import {
  QualityService, AqlPlan, CreateAqlPlanRequest, CreateAqlRowRequest,
} from './quality.service';

@Component({
  selector: 'app-quality-aql',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, ButtonComponent, SkeletonComponent,
    ModalComponent, EmptyStateComponent, IconComponent, BadgeComponent],
  templateUrl: './quality-aql.component.html',
})
export class QualityAqlComponent implements OnInit {
  private readonly service = inject(QualityService);
  private readonly toast = inject(ToastService);

  plans = signal<AqlPlan[]>([]);
  loading = signal(true);
  saving = signal(false);

  showForm = signal(false);
  showDeleteModal = signal(false);
  showEvalModal = signal(false);
  deletingPlan = signal<AqlPlan | null>(null);
  evalPlan = signal<AqlPlan | null>(null);

  formName = signal('');
  formAqlLevel = signal('II');
  formRows = signal<{ lotSizeMin: number; lotSizeMax: number; sampleSize: number; acceptNumber: number; rejectNumber: number }[]>([]);

  evalLotSize = signal(0);
  evalDefects = signal(0);
  evalResult = signal<{ sampleSize: number; acceptNumber: number; rejectNumber: number; decision: string } | null>(null);
  evalLoading = signal(false);

  readonly aqlLevels = ['I', 'II', 'III', 'S-1', 'S-2', 'S-3', 'S-4'];

  decisionTone(decision: string): BadgeTone {
    return decision === 'Accept' ? 'success' : 'danger';
  }

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    try { this.plans.set(await this.service.getAqlPlans()); } finally { this.loading.set(false); }
  }

  openCreate() {
    this.formName.set('');
    this.formAqlLevel.set('II');
    this.formRows.set([{ lotSizeMin: 1, lotSizeMax: 50, sampleSize: 5, acceptNumber: 0, rejectNumber: 1 }]);
    this.showForm.set(true);
  }

  addRow() {
    const rows = this.formRows();
    const last = rows[rows.length - 1];
    const nextMin = last ? last.lotSizeMax + 1 : 1;
    this.formRows.update(r => [...r, { lotSizeMin: nextMin, lotSizeMax: nextMin + 49, sampleSize: 8, acceptNumber: 0, rejectNumber: 1 }]);
  }

  removeRow(i: number) {
    this.formRows.update(r => r.filter((_, idx) => idx !== i));
  }

  updateRow(i: number, field: keyof CreateAqlRowRequest, value: number) {
    this.formRows.update(rows => rows.map((r, idx) => idx === i ? { ...r, [field]: value } : r));
  }

  async save() {
    if (!this.formName().trim()) { this.toast.error('Plan name is required'); return; }
    if (this.formRows().length === 0) { this.toast.error('Add at least one row'); return; }
    const request: CreateAqlPlanRequest = {
      name: this.formName().trim(),
      aqlLevel: this.formAqlLevel(),
      rows: this.formRows().map(r => ({ ...r })),
    };
    this.saving.set(true);
    try {
      await this.service.createAqlPlan(request);
      this.toast.success('AQL plan created');
      this.showForm.set(false);
      await this.load();
    } catch { this.toast.error('Failed to create AQL plan'); }
    finally { this.saving.set(false); }
  }

  openDelete(p: AqlPlan) {
    this.deletingPlan.set(p);
    this.showDeleteModal.set(true);
  }

  async confirmDelete() {
    const p = this.deletingPlan();
    if (!p) return;
    this.saving.set(true);
    try {
      await this.service.deleteAqlPlan(p.id);
      this.toast.success('AQL plan deleted');
      this.showDeleteModal.set(false);
      this.deletingPlan.set(null);
      await this.load();
    } catch { this.toast.error('Failed to delete plan'); }
    finally { this.saving.set(false); }
  }

  openEvaluator(p: AqlPlan) {
    this.evalPlan.set(p);
    this.evalLotSize.set(0);
    this.evalDefects.set(0);
    this.evalResult.set(null);
    this.showEvalModal.set(true);
  }

  async evaluate() {
    const p = this.evalPlan();
    if (!p) return;
    if (this.evalLotSize() <= 0) { this.toast.error('Enter a valid lot size'); return; }
    this.evalLoading.set(true);
    try {
      const result = await this.service.evaluateAql(p.id, {
        planId: p.id,
        lotSize: this.evalLotSize(),
        defectsFound: this.evalDefects(),
      });
      this.evalResult.set(result);
    } catch { this.toast.error('Evaluation failed'); }
    finally { this.evalLoading.set(false); }
  }
}
