import { Component, inject, signal } from '@angular/core';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';

@Component({
  selector: 'app-sales-reports',
  standalone: true,
  imports: [AiReportPanelComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent],
  template: `
    <div class="max-w-4xl">
      <app-page-header title="Sales Reports" subtitle="AI-generated insights on revenue, customers, and product performance.">
        @if (aiFeature.isModuleEnabled('sales')) {
          <app-button (click)="showAiPanel.set(true)">
            <app-icon name="sparkle" [size]="3.5" />
            Generate AI report
          </app-button>
        }
      </app-page-header>

      @if (!aiFeature.isModuleEnabled('sales')) {
        <app-card>
          <div class="flex flex-col items-center gap-3 py-12 text-center">
            <app-icon name="sparkle" [size]="8" class="text-fg-muted" />
            <p class="text-sm font-medium text-fg">AI reports not enabled</p>
            <p class="max-w-sm text-sm text-fg-muted">Enable AI features for the Sales module in Organisation Settings → AI Features.</p>
          </div>
        </app-card>
      } @else {
        <app-card>
          <div class="flex flex-col items-center gap-4 py-16 text-center">
            <span class="flex size-14 items-center justify-center rounded-2xl bg-success-bg text-success">
              <app-icon name="sparkle" [size]="7" />
            </span>
            <div>
              <p class="text-base font-semibold text-fg">AI-powered sales insights</p>
              <p class="mt-1 max-w-sm text-sm text-fg-muted">
                Generate reports on revenue trends, top customers, product performance, and sales pipeline health.
              </p>
            </div>
            <app-button (click)="showAiPanel.set(true)">
              <app-icon name="sparkle" [size]="3.5" />
              Generate report
            </app-button>
          </div>
        </app-card>
      }
    </div>

    @if (showAiPanel()) {
      <app-ai-report-panel moduleId="sales" (close)="showAiPanel.set(false)" />
    }
  `,
})
export class SalesReportsComponent {
  protected readonly aiFeature = inject(AiFeatureService);
  readonly showAiPanel = signal(false);
}
