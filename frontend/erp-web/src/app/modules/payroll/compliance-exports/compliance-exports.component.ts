import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { currentFinancialYearStartYear, financialYearDisplay } from '../tax-slabs/tax-slab.service';
import { ComplianceExportService } from './compliance-export.service';

const QUARTER_OPTIONS: SelectOption[] = [
  { value: '1', label: 'Q1 (Apr-Jun)' },
  { value: '2', label: 'Q2 (Jul-Sep)' },
  { value: '3', label: 'Q3 (Oct-Dec)' },
  { value: '4', label: 'Q4 (Jan-Mar)' },
];

@Component({
  selector: 'app-compliance-exports',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './compliance-exports.component.html',
})
export class ComplianceExportsComponent {
  private readonly complianceExportService = inject(ComplianceExportService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Payroll' }];
  readonly quarterOptions = QUARTER_OPTIONS;

  private readonly currentFy = currentFinancialYearStartYear();
  readonly financialYearOptions = [this.currentFy - 1, this.currentFy].map((year) => ({
    value: String(year),
    label: `FY ${financialYearDisplay(year)}`,
  }));

  financialYearStartYear = String(this.currentFy);
  quarter = '1';
  downloadingForm24Q = signal(false);

  async downloadForm24Q(): Promise<void> {
    this.downloadingForm24Q.set(true);
    try {
      const fy = Number(this.financialYearStartYear);
      const q = Number(this.quarter);
      const fileName = `Form24Q-Q${q}-${financialYearDisplay(fy)}.txt`;
      await this.complianceExportService.downloadForm24Q(fy, q, fileName);
      this.toast.success('Form 24Q generated.');
    } catch {
      this.toast.error('Could not generate Form 24Q — no completed payroll for that quarter.');
    } finally {
      this.downloadingForm24Q.set(false);
    }
  }
}
