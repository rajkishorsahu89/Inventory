import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { AssetAudit, AssetAuditItem, AssetsService, CreateAuditRequest, VerifyAuditItemRequest } from './assets.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral',
  InProgress: 'primary',
  Completed: 'success',
  Pending: 'neutral',
  Verified: 'success',
  NotFound: 'danger',
  Damaged: 'warning',
};

@Component({
  selector: 'app-asset-audit',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './asset-audit.component.html',
})
export class AssetAuditComponent implements OnInit {
  private readonly svc = inject(AssetsService);
  private readonly toast = inject(ToastService);

  audits = signal<AssetAudit[]>([]);
  loading = signal(true);

  selectedAudit = signal<AssetAudit | null>(null);
  auditItems = signal<AssetAuditItem[]>([]);
  itemsLoading = signal(false);

  showCreateModal = signal(false);
  createSaving = signal(false);
  createForm: CreateAuditRequest = {
    title: '',
    description: null,
    auditDate: new Date().toISOString().slice(0, 10),
    initiatedBy: '',
    assetIds: null,
  };
  createError = signal('');

  verifyingItem = signal<AssetAuditItem | null>(null);
  verifyForm: VerifyAuditItemRequest = { status: 'Verified', verifiedBy: '', condition: '', notes: '' };
  verifySaving = signal(false);

  statusTone(s: string): BadgeTone { return STATUS_TONES[s] ?? 'neutral'; }

  progress(audit: AssetAudit): number {
    if (audit.totalItems === 0) return 0;
    return Math.round((audit.verifiedItems / audit.totalItems) * 100);
  }

  async ngOnInit() {
    await this.refresh();
  }

  async refresh() {
    this.loading.set(true);
    try {
      this.audits.set(await this.svc.getAudits());
    } catch { this.toast.error('Failed to load audits.'); }
    finally { this.loading.set(false); }
  }

  async openAudit(audit: AssetAudit) {
    this.selectedAudit.set(audit);
    this.itemsLoading.set(true);
    try {
      this.auditItems.set(await this.svc.getAuditItems(audit.id));
    } finally { this.itemsLoading.set(false); }
  }

  closeAuditDetail() {
    this.selectedAudit.set(null);
    this.auditItems.set([]);
  }

  openCreate() {
    this.createForm = {
      title: '',
      description: null,
      auditDate: new Date().toISOString().slice(0, 10),
      initiatedBy: '',
      assetIds: null,
    };
    this.createError.set('');
    this.showCreateModal.set(true);
  }

  async saveCreate() {
    if (!this.createForm.title.trim() || !this.createForm.initiatedBy.trim()) {
      this.createError.set('Title and Initiated By are required.');
      return;
    }
    this.createSaving.set(true);
    try {
      await this.svc.createAudit(this.createForm);
      this.toast.success('Audit created.');
      this.showCreateModal.set(false);
      await this.refresh();
    } catch { this.createError.set('Could not create audit.'); }
    finally { this.createSaving.set(false); }
  }

  async startAudit(audit: AssetAudit) {
    try {
      await this.svc.startAudit(audit.id);
      this.toast.success('Audit started.');
      await this.refresh();
      if (this.selectedAudit()?.id === audit.id)
        this.selectedAudit.update(a => a ? { ...a, status: 'InProgress' } : a);
    } catch { this.toast.error('Could not start audit.'); }
  }

  async completeAudit(audit: AssetAudit) {
    try {
      await this.svc.completeAudit(audit.id);
      this.toast.success('Audit completed.');
      await this.refresh();
      if (this.selectedAudit()?.id === audit.id)
        this.selectedAudit.update(a => a ? { ...a, status: 'Completed' } : a);
    } catch { this.toast.error('Could not complete audit.'); }
  }

  openVerify(item: AssetAuditItem) {
    this.verifyingItem.set(item);
    this.verifyForm = { status: 'Verified', verifiedBy: '', condition: 'Good', notes: '' };
  }

  async saveVerify() {
    const item = this.verifyingItem();
    if (!item) return;
    this.verifySaving.set(true);
    try {
      await this.svc.verifyAuditItem(item.id, this.verifyForm);
      this.toast.success('Item verified.');
      this.verifyingItem.set(null);
      this.auditItems.update(list =>
        list.map(i => i.id === item.id ? { ...i, status: this.verifyForm.status,
          verifiedBy: this.verifyForm.verifiedBy, condition: this.verifyForm.condition } : i)
      );
      this.selectedAudit.update(a => {
        if (!a) return a;
        const verified = this.auditItems().filter(i => i.status !== 'Pending').length;
        return { ...a, verifiedItems: verified };
      });
    } catch { this.toast.error('Could not save verification.'); }
    finally { this.verifySaving.set(false); }
  }
}
