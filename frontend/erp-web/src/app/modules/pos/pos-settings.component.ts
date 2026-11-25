import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PosService, PosHardwareSettingsDto } from './pos.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';

@Component({
  selector: 'app-pos-settings',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, IconComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="POS Settings" subtitle="Configure hardware integration and receipt printing." />

      @if (loading()) {
        <app-card><div class="p-5"><app-skeleton [rows]="4" /></div></app-card>
      } @else {
        <app-card>
          <div class="px-5 py-4 border-b border-border">
            <h3 class="text-[13px] font-semibold text-fg flex items-center gap-2">
              <app-icon name="printer" [size]="4" class="text-primary" /> Hardware Integration
            </h3>
            <p class="mt-0.5 text-[12px] text-fg-muted">Connect cash drawers and receipt printers via local webhook bridges.</p>
          </div>
          <div class="p-5 space-y-5">
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Cash Drawer Webhook URL</label>
              <input type="url" [(ngModel)]="form.cashDrawerWebhookUrl" placeholder="http://localhost:8080/open-drawer"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
              <p class="mt-1 text-[11px] text-fg-muted">A POST request is sent here after each completed sale — configure your local cash drawer server.</p>
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Receipt Printer Webhook URL</label>
              <input type="url" [(ngModel)]="form.receiptPrinterWebhookUrl" placeholder="http://localhost:8080/print"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
              <p class="mt-1 text-[11px] text-fg-muted">POST with receipt JSON — connect to your ESC/POS bridge server.</p>
            </div>
            <div>
              <label class="flex cursor-pointer items-center gap-3">
                <input type="checkbox" [(ngModel)]="form.printReceiptOnSale" class="h-4 w-4 rounded" />
                <span class="text-[13px] text-fg">Auto-print receipt on each sale (opens browser print dialog)</span>
              </label>
            </div>
          </div>
          <div class="px-5 pb-5 flex justify-end">
            <app-button [loading]="saving()" (click)="save()">
              <app-icon name="check" [size]="3.5" /> Save Settings
            </app-button>
          </div>
        </app-card>
      }
    </div>
  `,
})
export class PosSettingsComponent implements OnInit {
  private svc = inject(PosService);
  private toast = inject(ToastService);

  loading = signal(true);
  saving = signal(false);
  form: PosHardwareSettingsDto = { cashDrawerWebhookUrl: null, receiptPrinterWebhookUrl: null, printReceiptOnSale: false };

  async ngOnInit() {
    try {
      const s = await this.svc.getHardwareSettings();
      this.form = { cashDrawerWebhookUrl: s.cashDrawerWebhookUrl, receiptPrinterWebhookUrl: s.receiptPrinterWebhookUrl, printReceiptOnSale: s.printReceiptOnSale };
    } catch { this.toast.error('Failed to load settings.'); }
    finally { this.loading.set(false); }
  }

  async save() {
    this.saving.set(true);
    try {
      await this.svc.saveHardwareSettings(this.form);
      this.toast.success('Settings saved.');
    } catch { this.toast.error('Failed to save settings.'); }
    finally { this.saving.set(false); }
  }
}
