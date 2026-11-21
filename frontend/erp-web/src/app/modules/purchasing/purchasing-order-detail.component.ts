import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { PurchaseOrder, PurchasingService } from './purchasing.service';
import { WorkflowsService, WorkflowInstance } from '../workflows/workflows.service';

@Component({
  selector: 'app-purchasing-order-detail',
  standalone: true,
  imports: [DatePipe, RouterLink, BadgeComponent, ButtonComponent, IconComponent,
    ModalComponent, PageHeaderComponent, SkeletonComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-order-detail.component.html',
})
export class PurchasingOrderDetailComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  private readonly workflowsSvc = inject(WorkflowsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  order = signal<PurchaseOrder | null>(null);
  loading = signal(true);
  acting = signal(false);
  wf = signal<WorkflowInstance | null>(null);

  confirmAction = signal<'approve' | 'receive' | 'cancel' | null>(null);

  readonly steps = ['Draft', 'Submitted', 'Approved', 'Received'] as const;

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id')!;
    await this.load(id);
  }

  private async load(id: string): Promise<void> {
    this.loading.set(true);
    try {
      const [order] = await Promise.all([
        this.service.getOrder(id),
        this.workflowsSvc.getInstanceByEntity('PurchaseOrder', id)
          .then(w => this.wf.set(w)).catch(() => {}),
      ]);
      this.order.set(order);
    } catch {
      this.toast.error('Could not load purchase order.');
      this.router.navigate(['/purchasing/orders']);
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return ({ Draft: 'neutral', Submitted: 'warning', Approved: 'primary',
      Received: 'success', Cancelled: 'danger', PartiallyReceived: 'warning' } as Record<string, BadgeTone>)[status] ?? 'neutral';
  }

  stepStatus(orderStatus: string, step: string): 'done' | 'current' | 'pending' {
    if (orderStatus === 'Cancelled') return 'pending';
    const idx = this.steps.indexOf(step as typeof this.steps[number]);
    const cur = this.steps.indexOf(orderStatus as typeof this.steps[number]);
    if (idx < cur) return 'done';
    if (idx === cur) return 'current';
    return 'pending';
  }

  orderSubtotal(o: PurchaseOrder): number { return o.lines.reduce((s, l) => s + l.orderedQty * l.unitPrice, 0); }
  orderTax(o: PurchaseOrder): number { return o.lines.reduce((s, l) => s + l.orderedQty * l.unitPrice * l.taxRatePercent / 100, 0); }
  orderTotal(o: PurchaseOrder): number { return this.orderSubtotal(o) + this.orderTax(o); }
  lineTotal(orderedQty: number, unitPrice: number, taxRatePercent: number): number {
    return orderedQty * unitPrice * (1 + taxRatePercent / 100);
  }

  async act(action: () => Promise<unknown>): Promise<void> {
    this.acting.set(true);
    this.confirmAction.set(null);
    try {
      await action();
      await this.load(this.order()!.id);
      this.toast.success('Done.');
    } catch { this.toast.error('Action failed.'); }
    finally { this.acting.set(false); }
  }

  submit()   { this.act(() => this.service.submitOrder(this.order()!.id)); }
  approve()  { this.act(() => this.service.approveOrder(this.order()!.id)); }
  receive()  { this.act(() => this.service.receiveOrder(this.order()!.id)); }
  cancel()   { this.act(() => this.service.cancelOrder(this.order()!.id)); }

  async downloadPdf(): Promise<void> {
    const o = this.order()!;
    try {
      const blob = await this.service.downloadPurchaseOrderPdf(o.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = `${o.poNumber}.pdf`; a.click();
      setTimeout(() => URL.revokeObjectURL(url), 5000);
    } catch { this.toast.error('Could not download PDF.'); }
  }

  async emailPo(): Promise<void> {
    this.acting.set(true);
    try {
      await this.service.emailPurchaseOrder(this.order()!.id);
      this.toast.success(`PO emailed to supplier.`);
    } catch (err: unknown) {
      const msg = (err as { error?: { message?: string } })?.error?.message ?? 'Could not send email.';
      this.toast.error(msg);
    } finally { this.acting.set(false); }
  }
}
