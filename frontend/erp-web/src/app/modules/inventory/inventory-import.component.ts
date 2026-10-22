import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { BulkImportProductRequest, BulkImportResult, InventoryService } from './inventory.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

@Component({
  selector: 'app-inventory-import',
  standalone: true,
  imports: [RouterLink, PageHeaderComponent, ButtonComponent, CardComponent, IconComponent],
  templateUrl: './inventory-import.component.html',
})
export class InventoryImportComponent {
  private readonly service = inject(InventoryService);
  readonly orgCurrency = inject(OrgCurrencyService);

  importing = signal(false);
  result = signal<BulkImportResult | null>(null);
  error = signal('');
  preview = signal<BulkImportProductRequest[]>([]);
  fileName = signal('');

  readonly TEMPLATE_HEADERS = 'name,sku,category,unit_price,reorder_level,unit,initial_stock';
  readonly SAMPLE_ROWS = [
    'Widget A,WGT-001,Electronics,250.00,10,pcs,50',
    'Bolt M8,BLT-M8,Hardware,2.50,100,pcs,500',
    'Engine Oil 5W30,OIL-5W30,Lubricants,450.00,20,ltr,100',
  ].join('\n');

  onFileChange(event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    this.fileName.set(file.name);
    this.result.set(null);
    this.error.set('');
    const reader = new FileReader();
    reader.onload = (e) => {
      const text = e.target?.result as string;
      const parsed = this.parseCsv(text);
      this.preview.set(parsed.rows);
      if (parsed.error) this.error.set(parsed.error);
    };
    reader.readAsText(file);
  }

  private parseCsv(text: string): { rows: BulkImportProductRequest[]; error: string } {
    const lines = text.split(/\r?\n/).filter(l => l.trim());
    if (lines.length < 2) return { rows: [], error: 'CSV must have a header row and at least one data row.' };

    const header = lines[0].toLowerCase().replace(/\s/g, '');
    const expected = this.TEMPLATE_HEADERS.replace(/\s/g, '');
    if (header !== expected) return { rows: [], error: `Header mismatch. Expected: ${this.TEMPLATE_HEADERS}` };

    const rows: BulkImportProductRequest[] = [];
    for (let i = 1; i < lines.length; i++) {
      const cols = lines[i].split(',');
      if (cols.length < 7) continue;
      rows.push({
        name: cols[0].trim(),
        sku: cols[1].trim(),
        category: cols[2].trim() || null,
        unitPrice: parseFloat(cols[3]) || 0,
        reorderLevel: parseInt(cols[4]) || 0,
        unit: cols[5].trim() || 'pcs',
        initialStock: parseInt(cols[6]) || 0,
      });
    }
    return { rows, error: '' };
  }

  async runImport() {
    if (!this.preview().length) return;
    this.importing.set(true);
    try {
      const res = await this.service.bulkImport(this.preview());
      this.result.set(res);
      this.preview.set([]);
    } catch {
      this.error.set('Import failed. Please try again.');
    } finally {
      this.importing.set(false);
    }
  }

  downloadTemplate() {
    const content = `${this.TEMPLATE_HEADERS}\n${this.SAMPLE_ROWS}`;
    const blob = new Blob([content], { type: 'text/csv' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = 'product-import-template.csv'; a.click();
    URL.revokeObjectURL(url);
  }

  reset() {
    this.preview.set([]); this.result.set(null); this.error.set(''); this.fileName.set('');
  }
}
