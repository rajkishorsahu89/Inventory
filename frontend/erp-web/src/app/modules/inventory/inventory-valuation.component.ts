import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { InventoryService, StockValuationLine } from './inventory.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';

@Component({
  selector: 'app-inventory-valuation',
  standalone: true,
  imports: [CommonModule, PageHeaderComponent, ButtonComponent],
  templateUrl: './inventory-valuation.component.html',
})
export class InventoryValuationComponent implements OnInit {
  constructor(private inventoryService: InventoryService) {}

  lines = signal<StockValuationLine[]>([]);
  loading = signal(false);

  readonly totalValue = computed(() => this.lines().reduce((s, l) => s + l.totalValue, 0));
  readonly totalItems = computed(() => this.lines().reduce((s, l) => s + l.currentStock, 0));

  ngOnInit() { this.load(); }

  async load() {
    this.loading.set(true);
    try { this.lines.set(await this.inventoryService.getStockValuation()); }
    finally { this.loading.set(false); }
  }
}
