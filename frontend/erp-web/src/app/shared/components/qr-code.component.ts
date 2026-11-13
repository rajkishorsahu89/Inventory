import { Component, ElementRef, OnChanges, ViewChild, input } from '@angular/core';
import QRCode from 'qrcode';

@Component({
  selector: 'app-qr-code',
  standalone: true,
  template: `<canvas #canvas class="rounded-[5px]"></canvas>`,
})
export class QrCodeComponent implements OnChanges {
  value = input.required<string>();

  @ViewChild('canvas', { static: true }) canvasRef!: ElementRef<HTMLCanvasElement>;

  ngOnChanges(): void {
    QRCode.toCanvas(this.canvasRef.nativeElement, this.value(), {
      width: 180,
      margin: 2,
      color: { dark: '#0f172a', light: '#ffffff' },
    }).catch(() => {});
  }
}
