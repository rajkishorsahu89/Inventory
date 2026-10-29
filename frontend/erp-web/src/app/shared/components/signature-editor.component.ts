import {
  AfterViewInit, Component, ElementRef, Input, OnChanges, OnDestroy,
  SimpleChanges, ViewChild, output, signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from './button.component';
import { IconComponent } from './icon.component';

interface Rect { x: number; y: number; w: number; h: number; }

@Component({
  selector: 'app-signature-editor',
  standalone: true,
  imports: [FormsModule, ButtonComponent, IconComponent],
  styles: [`
    :host { display: block; }
    .checker {
      background-image: linear-gradient(45deg, #e5e7eb 25%, transparent 25%),
        linear-gradient(-45deg, #e5e7eb 25%, transparent 25%),
        linear-gradient(45deg, transparent 75%, #e5e7eb 75%),
        linear-gradient(-45deg, transparent 75%, #e5e7eb 75%);
      background-size: 14px 14px;
      background-position: 0 0, 0 7px, 7px -7px, -7px 0px;
    }
  `],
  template: `
    <div class="space-y-3">
      <!-- Canvas -->
      <div class="checker relative select-none overflow-hidden rounded-xl border border-border">
        <canvas #canvas
          [style.cursor]="cropMode() ? 'crosshair' : 'default'"
          class="block w-full touch-none"
          (mousedown)="onDown($event)" (mousemove)="onMove($event)"
          (mouseup)="onUp()" (mouseleave)="onUp()"
          (touchstart)="onTouchStart($event)" (touchmove)="onTouchMove($event)"
          (touchend)="onUp()">
        </canvas>
      </div>

      <!-- Toolbar -->
      <div class="flex flex-wrap items-center gap-2 rounded-xl border border-border bg-surface-hover px-3 py-2">
        <!-- Crop toggle -->
        <app-button [variant]="cropMode() ? 'primary' : 'secondary'" (click)="toggleCrop()">
          <app-icon name="maximize" [size]="3.5" />
          {{ cropMode() && hasCrop() ? 'Drag to adjust' : cropMode() ? 'Drag to select…' : 'Crop' }}
        </app-button>

        @if (cropMode() && hasCrop()) {
          <app-button (click)="applyCrop()">Apply crop</app-button>
          <app-button variant="ghost" (click)="clearCrop()">Cancel</app-button>
        }

        <div class="ml-auto flex items-center gap-2.5">
          <label class="flex cursor-pointer items-center gap-1.5">
            <input type="checkbox" [ngModel]="removeBg()" (ngModelChange)="setRemoveBg($event)"
              class="size-3.5 cursor-pointer accent-primary" />
            <span class="text-[12px] font-medium text-fg">Remove background</span>
          </label>
          @if (removeBg()) {
            <div class="flex items-center gap-1.5">
              <span class="text-[11px] text-fg-muted">Tolerance</span>
              <input type="range" min="5" max="80" step="1"
                [ngModel]="tolerance()" (ngModelChange)="setTolerance($event)"
                class="h-1.5 w-20 cursor-pointer accent-primary" />
              <span class="w-5 text-right text-[11px] tabular-nums text-fg-muted">{{ tolerance() }}</span>
            </div>
          }
        </div>
      </div>

      <!-- Apply button -->
      <div class="flex justify-end">
        <app-button (click)="applyAndEmit()">Apply edits</app-button>
      </div>
    </div>
  `,
})
export class SignatureEditorComponent implements AfterViewInit, OnChanges, OnDestroy {
  @Input({ required: true }) src = '';
  readonly applied = output<string>();

  @ViewChild('canvas') canvasRef!: ElementRef<HTMLCanvasElement>;

  removeBg = signal(false);
  tolerance = signal(30);
  cropMode = signal(false);
  hasCrop = signal(false);

  private baseCanvas: HTMLCanvasElement | null = null; // current editable base
  private cropRect: Rect | null = null;
  private dragStart: { x: number; y: number } | null = null;
  private dragging = false;
  private resizeObs: ResizeObserver | null = null;

  ngAfterViewInit(): void {
    this.resizeObs = new ResizeObserver(() => this.render());
    this.resizeObs.observe(this.canvasRef.nativeElement.parentElement!);
    this.loadImage();
  }

  ngOnChanges(c: SimpleChanges): void {
    if (c['src'] && !c['src'].firstChange && this.canvasRef) this.loadImage();
  }

  ngOnDestroy(): void {
    this.resizeObs?.disconnect();
  }

  private loadImage(): void {
    const img = new Image();
    img.onload = () => {
      const c = document.createElement('canvas');
      c.width = img.naturalWidth;
      c.height = img.naturalHeight;
      c.getContext('2d')!.drawImage(img, 0, 0);
      this.baseCanvas = c;
      this.cropRect = null;
      this.hasCrop.set(false);
      this.cropMode.set(false);
      this.render();
    };
    img.src = this.src;
  }

  // ── Rendering ─────────────────────────────────────────────────────────────

  private render(): void {
    if (!this.baseCanvas) return;
    const el = this.canvasRef.nativeElement;
    const W = this.baseCanvas.width;
    const H = this.baseCanvas.height;
    const containerW = el.parentElement!.clientWidth || 400;
    const scale = Math.min(1, containerW / W);

    el.width = Math.round(W * scale);
    el.height = Math.round(H * scale);

    const ctx = el.getContext('2d')!;
    ctx.clearRect(0, 0, el.width, el.height);

    const src = this.removeBg() ? this.buildBgRemoved(this.baseCanvas) : this.baseCanvas;
    ctx.drawImage(src, 0, 0, el.width, el.height);

    if (this.cropMode() && this.cropRect) this.drawCropOverlay(ctx, el.width, el.height, scale);
  }

  private drawCropOverlay(ctx: CanvasRenderingContext2D, cw: number, ch: number, scale: number): void {
    const r = this.cropRect!;
    const dx = r.x * scale, dy = r.y * scale, dw = r.w * scale, dh = r.h * scale;

    ctx.save();
    ctx.fillStyle = 'rgba(0,0,0,0.45)';
    ctx.fillRect(0, 0, cw, dy);
    ctx.fillRect(0, dy + dh, cw, ch - dy - dh);
    ctx.fillRect(0, dy, dx, dh);
    ctx.fillRect(dx + dw, dy, cw - dx - dw, dh);

    ctx.strokeStyle = 'rgba(255,255,255,0.9)';
    ctx.lineWidth = 1.5;
    ctx.setLineDash([5, 4]);
    ctx.strokeRect(dx, dy, dw, dh);

    // Rule-of-thirds lines
    ctx.strokeStyle = 'rgba(255,255,255,0.3)';
    ctx.lineWidth = 0.5;
    ctx.setLineDash([]);
    ctx.beginPath();
    for (const f of [1 / 3, 2 / 3]) {
      ctx.moveTo(dx + dw * f, dy); ctx.lineTo(dx + dw * f, dy + dh);
      ctx.moveTo(dx, dy + dh * f); ctx.lineTo(dx + dw, dy + dh * f);
    }
    ctx.stroke();

    // Corner + edge handles
    ctx.fillStyle = '#fff';
    for (const [hx, hy] of [
      [dx, dy], [dx + dw / 2, dy], [dx + dw, dy],
      [dx, dy + dh / 2], [dx + dw, dy + dh / 2],
      [dx, dy + dh], [dx + dw / 2, dy + dh], [dx + dw, dy + dh],
    ]) {
      ctx.beginPath(); ctx.arc(hx, hy, 4, 0, Math.PI * 2); ctx.fill();
    }
    ctx.restore();
  }

  // ── Background removal ─────────────────────────────────────────────────────

  private buildBgRemoved(source: HTMLCanvasElement): HTMLCanvasElement {
    const out = document.createElement('canvas');
    out.width = source.width; out.height = source.height;
    const ctx = out.getContext('2d')!;
    ctx.drawImage(source, 0, 0);
    const imgData = ctx.getImageData(0, 0, out.width, out.height);
    const px = imgData.data;

    const corners = [
      [0, 0], [out.width - 1, 0],
      [0, out.height - 1], [out.width - 1, out.height - 1],
    ];
    let rSum = 0, gSum = 0, bSum = 0;
    for (const [cx, cy] of corners) {
      const i = (cy * out.width + cx) * 4;
      rSum += px[i]; gSum += px[i + 1]; bSum += px[i + 2];
    }
    const bgR = rSum / 4, bgG = gSum / 4, bgB = bSum / 4;
    const tol = (this.tolerance() * 2.55) ** 2;

    for (let i = 0; i < px.length; i += 4) {
      const dr = px[i] - bgR, dg = px[i + 1] - bgG, db = px[i + 2] - bgB;
      const dist = dr * dr + dg * dg + db * db;
      if (dist < tol) {
        const edge = Math.max(0, (dist / tol - 0.65) / 0.35);
        px[i + 3] = Math.round(edge * px[i + 3]);
      }
    }
    ctx.putImageData(imgData, 0, 0);
    return out;
  }

  // ── Crop interaction ───────────────────────────────────────────────────────

  private canvasPos(clientX: number, clientY: number): { x: number; y: number } {
    const el = this.canvasRef.nativeElement;
    const rect = el.getBoundingClientRect();
    const scale = el.width / rect.width;
    return {
      x: Math.max(0, Math.min((clientX - rect.left) * scale, el.width)),
      y: Math.max(0, Math.min((clientY - rect.top) * scale, el.height)),
    };
  }

  private startDrag(cx: number, cy: number): void {
    if (!this.cropMode()) return;
    const el = this.canvasRef.nativeElement;
    const imgScale = el.width / (this.baseCanvas?.width ?? 1);
    const pos = this.canvasPos(cx, cy);
    this.dragStart = { x: pos.x / imgScale, y: pos.y / imgScale };
    this.dragging = true;
    this.cropRect = { x: this.dragStart.x, y: this.dragStart.y, w: 0, h: 0 };
    this.hasCrop.set(false);
  }

  private moveDrag(cx: number, cy: number): void {
    if (!this.dragging || !this.dragStart) return;
    const el = this.canvasRef.nativeElement;
    const imgScale = el.width / (this.baseCanvas?.width ?? 1);
    const pos = this.canvasPos(cx, cy);
    const ix = pos.x / imgScale, iy = pos.y / imgScale;
    this.cropRect = {
      x: Math.min(this.dragStart.x, ix),
      y: Math.min(this.dragStart.y, iy),
      w: Math.abs(ix - this.dragStart.x),
      h: Math.abs(iy - this.dragStart.y),
    };
    this.hasCrop.set(this.cropRect.w > 4 && this.cropRect.h > 4);
    this.render();
  }

  onDown(e: MouseEvent): void { this.startDrag(e.clientX, e.clientY); }
  onMove(e: MouseEvent): void { this.moveDrag(e.clientX, e.clientY); }
  onUp(): void { this.dragging = false; this.dragStart = null; }

  onTouchStart(e: TouchEvent): void {
    e.preventDefault();
    this.startDrag(e.touches[0].clientX, e.touches[0].clientY);
  }
  onTouchMove(e: TouchEvent): void {
    e.preventDefault();
    this.moveDrag(e.touches[0].clientX, e.touches[0].clientY);
  }

  toggleCrop(): void {
    this.cropMode.update(v => !v);
    if (!this.cropMode()) this.clearCrop();
  }

  clearCrop(): void {
    this.cropRect = null;
    this.hasCrop.set(false);
    this.cropMode.set(false);
    this.render();
  }

  applyCrop(): void {
    if (!this.cropRect || !this.baseCanvas) return;
    const { x, y, w, h } = this.cropRect;
    const cx = Math.round(x), cy = Math.round(y);
    const cw = Math.max(1, Math.round(w)), ch = Math.max(1, Math.round(h));
    const cropped = document.createElement('canvas');
    cropped.width = cw; cropped.height = ch;
    cropped.getContext('2d')!.drawImage(this.baseCanvas, cx, cy, cw, ch, 0, 0, cw, ch);
    this.baseCanvas = cropped;
    this.clearCrop();
  }

  setRemoveBg(v: boolean): void { this.removeBg.set(v); this.render(); }
  setTolerance(v: number): void { this.tolerance.set(Number(v)); this.render(); }

  // ── Export ─────────────────────────────────────────────────────────────────

  applyAndEmit(): void {
    if (!this.baseCanvas) return;
    const src = this.removeBg() ? this.buildBgRemoved(this.baseCanvas) : this.baseCanvas;
    this.applied.emit(src.toDataURL('image/png'));
  }
}
