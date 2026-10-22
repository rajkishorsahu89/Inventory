import { Injectable, inject, signal } from '@angular/core';
import { InventoryService } from './inventory.service';

@Injectable({ providedIn: 'root' })
export class InventoryAlertStore {
  private readonly inventoryService = inject(InventoryService);
  readonly lowStockCount = signal(0);

  async load(): Promise<void> {
    try {
      const products = await this.inventoryService.getAll();
      this.lowStockCount.set(
        products.filter(p => p.isActive && p.currentStock >= 0 && p.currentStock <= p.reorderLevel).length
      );
    } catch { /* silent — badge stays 0 */ }
  }
}
