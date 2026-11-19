import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { InventoryService, Product, ProductImage, StockMovement, StockLot, ProductVariantGroup, ProductKit, KitLineItem } from './inventory.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { StatCardComponent, StatTone } from '../../shared/components/stat-card.component';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { ToastService } from '../../core/toast/toast.service';
import { QrCodeComponent } from '../../shared/components/qr-code.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { FormsModule } from '@angular/forms';
import QRCode from 'qrcode';
import JsBarcode from 'jsbarcode';

type Tab = 'overview' | 'history' | 'lots' | 'variants' | 'images' | 'barcode' | 'kitting';

function generateBarcodeDataUrl(value: string): Promise<string> {
  return new Promise((resolve, reject) => {
    const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    try {
      JsBarcode(svg, value, { format: 'CODE128', width: 2, height: 60, displayValue: true, fontSize: 14, margin: 6 });
      const xml = new XMLSerializer().serializeToString(svg);
      resolve('data:image/svg+xml;base64,' + btoa(unescape(encodeURIComponent(xml))));
    } catch {
      reject(new Error('Barcode generation failed'));
    }
  });
}

@Component({
  selector: 'app-inventory-product-detail',
  standalone: true,
  imports: [RouterLink, CurrencyPipe, DatePipe, DecimalPipe, FormsModule,
    PageHeaderComponent, ButtonComponent, BadgeComponent, StatCardComponent,
    IconComponent, SkeletonComponent, ModalComponent, OrgCurrencyPipe, QrCodeComponent,
    SelectComponent],
  templateUrl: './inventory-product-detail.component.html',
})
export class InventoryProductDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private svc = inject(InventoryService);
  private toast = inject(ToastService);

  loading = signal(true);
  product = signal<Product | null>(null);
  movements = signal<StockMovement[]>([]);
  lots = signal<StockLot[]>([]);
  variantGroup = signal<ProductVariantGroup | null>(null);
  images = signal<ProductImage[]>([]);
  kitData = signal<ProductKit | null>(null);
  activeTab = signal<Tab>('overview');

  // Kit editing state
  kitEditLines = signal<{ componentProductId: string; componentProductName: string; componentSku: string; qty: number }[]>([]);
  kitEditing = signal(false);
  kitSaving = signal(false);
  allProducts = signal<Product[]>([]);

  readonly kitProductOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select component —' },
    ...this.allProducts().map(p => ({ value: p.id, label: `${p.name} (${p.sku})` })),
  ]);

  uploadingImage = signal(false);
  deletingImageId = signal<string | null>(null);
  settingPrimaryId = signal<string | null>(null);

  // Barcode tab mode
  barcodeTabMode = signal<'qr' | 'barcode'>('qr');
  barcodeTabUrls = signal<Record<string, string>>({});

  async switchBarcodeTabMode(mode: 'qr' | 'barcode') {
    this.barcodeTabMode.set(mode);
    if (mode === 'barcode' && Object.keys(this.barcodeTabUrls()).length === 0) {
      const p = this.product();
      const vg = this.variantGroup();
      if (!p) return;
      const skus = [p.sku, ...(vg?.variants.map(v => v.sku) ?? [])];
      const result: Record<string, string> = {};
      await Promise.all(skus.map(async sku => {
        try { result[sku] = await generateBarcodeDataUrl(sku); } catch { /* skip */ }
      }));
      this.barcodeTabUrls.set(result);
    }
  }

  // QR / Barcode modal for variants
  qrVariant = signal<{ sku: string; label: string } | null>(null);
  qrVariantDataUrl = signal<string | null>(null);
  qrVariantBarcodeUrl = signal<string | null>(null);
  qrVariantLoading = signal(false);
  qrVariantMode = signal<'qr' | 'barcode'>('qr');

  readonly stockTone = computed<StatTone>(() => {
    const p = this.product();
    if (!p) return 'primary';
    if (p.currentStock <= 0) return 'warning';
    if (p.currentStock <= p.reorderLevel) return 'warning';
    return 'success';
  });

  readonly stockBadgeTone = computed<BadgeTone>(() => {
    const p = this.product();
    if (!p) return 'neutral';
    if (p.currentStock <= 0) return 'danger';
    if (p.currentStock <= p.reorderLevel) return 'warning';
    return 'success';
  });

  readonly stockLabel = computed(() => {
    const p = this.product();
    if (!p) return '';
    if (p.currentStock <= 0) return 'Out of stock';
    if (p.currentStock <= p.reorderLevel) return 'Low stock';
    return 'In stock';
  });

  readonly totalValue = computed(() => {
    const p = this.product();
    return p ? p.currentStock * (p.unitCost ?? p.unitPrice ?? 0) : 0;
  });

  tabs: { id: Tab; label: string; icon: IconName }[] = [
    { id: 'overview',  label: 'Overview',    icon: 'file-text' },
    { id: 'history',   label: 'History',     icon: 'clock' },
    { id: 'lots',      label: 'Lots',        icon: 'box' },
    { id: 'variants',  label: 'Variants',    icon: 'grid' },
    { id: 'images',    label: 'Images',      icon: 'photo' },
    { id: 'barcode',   label: 'Barcode / QR', icon: 'qr-code' },
    { id: 'kitting',   label: 'Kit Components', icon: 'package' },
  ];

  async ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    try {
      const [product, movements, lots, variantGroup, images, kitData, allProducts] = await Promise.all([
        this.svc.getById(id),
        this.svc.getMovements(id),
        this.svc.getStockLots(id),
        this.svc.getVariantGroupByProduct(id),
        this.svc.getProductImages(id),
        this.svc.getKitLines(id),
        this.svc.getAll(),
      ]);
      this.product.set(product);
      this.movements.set(movements);
      this.lots.set(lots);
      this.variantGroup.set(variantGroup);
      this.images.set(images);
      this.kitData.set(kitData);
      this.allProducts.set(allProducts.filter(p => p.id !== id && p.isActive));
    } catch {
      this.router.navigate(['/inventory/products']);
    } finally {
      this.loading.set(false);
    }
  }

  movementTone(type: string): BadgeTone {
    if (type === 'In') return 'success';
    if (type === 'Out') return 'danger';
    return 'neutral';
  }

  movementLabel(type: string): string {
    if (type === 'In') return 'Stock In';
    if (type === 'Out') return 'Stock Out';
    if (type === 'Adjustment') return 'Adjustment';
    if (type === 'Transfer') return 'Transfer';
    return type;
  }

  back() { this.router.navigate(['/inventory/products']); }

  startKitEdit() {
    const kit = this.kitData();
    this.kitEditLines.set(kit ? kit.lines.map(l => ({ ...l })) : []);
    this.kitEditing.set(true);
  }

  cancelKitEdit() { this.kitEditing.set(false); }

  addKitLine() {
    this.kitEditLines.update(lines => [...lines, { componentProductId: '', componentProductName: '', componentSku: '', qty: 1 }]);
  }

  removeKitLine(i: number) {
    this.kitEditLines.update(lines => lines.filter((_, idx) => idx !== i));
  }

  onKitProductSelect(i: number, productId: string) {
    const p = this.allProducts().find(x => x.id === productId);
    if (p) {
      this.kitEditLines.update(lines => {
        const updated = [...lines];
        updated[i] = { ...updated[i], componentProductId: p.id, componentProductName: p.name, componentSku: p.sku };
        return updated;
      });
    }
  }

  async saveKitLines() {
    const p = this.product();
    if (!p) return;
    this.kitSaving.set(true);
    try {
      const lines: KitLineItem[] = this.kitEditLines()
        .filter(l => l.componentProductId && l.qty > 0)
        .map(l => ({ componentProductId: l.componentProductId, qty: l.qty }));
      await this.svc.setKitLines(p.id, { lines });
      this.kitData.set(await this.svc.getKitLines(p.id));
      this.kitEditing.set(false);
    } catch { this.toast.error('Failed to save kit components.'); }
    finally { this.kitSaving.set(false); }
  }

  // ── Images ──────────────────────────────────────────────────────────────────

  async onImageFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file || !this.product()) return;
    this.uploadingImage.set(true);
    try {
      const img = await this.svc.addProductImage(this.product()!.id, file);
      this.images.update(imgs => [...imgs, img]);
      this.toast.success('Image uploaded.');
    } catch {
      this.toast.error('Upload failed.');
    } finally {
      this.uploadingImage.set(false);
      input.value = '';
    }
  }

  async deleteImage(id: string) {
    this.deletingImageId.set(id);
    try {
      await this.svc.deleteProductImage(this.product()!.id, id);
      this.images.update(imgs => imgs.filter(i => i.id !== id));
    } catch {
      this.toast.error('Delete failed.');
    } finally {
      this.deletingImageId.set(null);
    }
  }

  async setPrimaryImage(id: string) {
    this.settingPrimaryId.set(id);
    try {
      await this.svc.setPrimaryProductImage(this.product()!.id, id);
      this.images.update(imgs => imgs.map(i => ({ ...i, isPrimary: i.id === id })));
    } catch {
      this.toast.error('Failed to set primary.');
    } finally {
      this.settingPrimaryId.set(null);
    }
  }

  async openVariantQr(sku: string, label: string): Promise<void> {
    this.qrVariant.set({ sku, label });
    this.qrVariantDataUrl.set(null);
    this.qrVariantBarcodeUrl.set(null);
    this.qrVariantMode.set('qr');
    this.qrVariantLoading.set(true);
    try {
      const [qrUrl, barcodeUrl] = await Promise.all([
        QRCode.toDataURL(sku, { width: 240, margin: 2, errorCorrectionLevel: 'M' }),
        generateBarcodeDataUrl(sku),
      ]);
      this.qrVariantDataUrl.set(qrUrl);
      this.qrVariantBarcodeUrl.set(barcodeUrl);
    } finally {
      this.qrVariantLoading.set(false);
    }
  }

  closeVariantQr(): void {
    this.qrVariant.set(null);
    this.qrVariantDataUrl.set(null);
    this.qrVariantBarcodeUrl.set(null);
  }

  printVariantLabel(sku: string, label: string): void {
    const qrUrl = this.qrVariantDataUrl();
    const bcUrl = this.qrVariantBarcodeUrl();
    if (!qrUrl) return;
    const isBarcode = this.qrVariantMode() === 'barcode';
    const imgStyle = isBarcode ? 'width:280px;height:auto' : 'width:160px;height:160px';
    const html = `<!DOCTYPE html><html><head><meta charset="utf-8"/><title>Label — ${sku}</title>
<style>body{font-family:Arial,sans-serif;text-align:center;padding:24px;margin:0}
img{display:block;margin:0 auto 8px;${imgStyle}}
.name{font-size:14px;font-weight:700;margin:4px 0 2px}.sku{font-size:11px;color:#666;margin:0}
@media print{body{padding:0}}</style></head><body>
<img src="${isBarcode && bcUrl ? bcUrl : qrUrl}" alt="label"/>
<p class="name">${label}</p>
<p class="sku">SKU: ${sku}</p>
<script>window.onload=function(){window.addEventListener(\"afterprint\",function(){window.close()});window.print()}<\/script>
</body></html>`;
    const w = window.open('', '_blank');
    if (w) { w.document.write(html); w.document.close(); }
  }

  async printQr(sku: string) {
    const isBarcode = this.barcodeTabMode() === 'barcode';
    let src: string;
    if (isBarcode) {
      src = this.barcodeTabUrls()[sku] ?? await generateBarcodeDataUrl(sku);
    } else {
      src = await QRCode.toDataURL(sku, { width: 280, margin: 2 });
    }
    const imgStyle = isBarcode ? 'max-width:300px;width:100%;height:auto' : 'width:280px;height:280px';
    const win = window.open('', '_blank', 'width=420,height=540');
    if (!win) return;
    win.document.write(`<!doctype html><html><head><title>${sku}</title>
      <style>
        body{margin:0;display:flex;flex-direction:column;align-items:center;justify-content:center;
             min-height:100vh;font-family:sans-serif;background:#fff;padding:20px;box-sizing:border-box}
        img{display:block;${imgStyle}}
        p{margin:14px 0 0;font-size:15px;font-weight:700;letter-spacing:0.06em;text-align:center}
      </style>
      </head><body>
        <img src="${src}" />
        <p>${sku}</p>
        <script>window.onload=function(){window.addEventListener(\"afterprint\",function(){window.close()});window.focus();window.print()}<\/script>
      </body></html>`);
    win.document.close();
  }
}
