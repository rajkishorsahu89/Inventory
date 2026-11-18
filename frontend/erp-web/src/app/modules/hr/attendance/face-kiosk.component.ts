import { Component, ElementRef, OnDestroy, OnInit, ViewChild, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { IconComponent } from '../../../shared/components/icon.component';
import { FaceAttendanceService, VerifyResult } from './face-attendance.service';

declare const faceapi: {
  nets: {
    tinyFaceDetector: { loadFromUri(uri: string): Promise<void> };
    faceLandmark68TinyNet: { loadFromUri(uri: string): Promise<void> };
    faceRecognitionNet: { loadFromUri(uri: string): Promise<void> };
  };
  TinyFaceDetectorOptions: new () => unknown;
  detectSingleFace(el: HTMLVideoElement, opts: unknown): {
    withFaceLandmarks(useTinyModel?: boolean): {
      withFaceDescriptor(): Promise<{ descriptor: Float32Array } | undefined>;
    };
  };
};

type KioskState = 'loading' | 'ready' | 'scanning' | 'checkin' | 'checkout' | 'confirm-checkout' | 'failed' | 'denied' | 'error';

@Component({
  selector: 'app-face-kiosk',
  standalone: true,
  imports: [DatePipe, IconComponent],
  templateUrl: './face-kiosk.component.html',
  styles: [`
    @keyframes spin { from { transform: rotate(0deg); } to { transform: rotate(360deg); } }
  `],
})
export class FaceKioskComponent implements OnInit, OnDestroy {
  @ViewChild('videoEl') videoEl!: ElementRef<HTMLVideoElement>;

  private readonly svc = inject(FaceAttendanceService);
  private readonly router = inject(Router);

  isKioskRoute(): boolean { return this.router.url.startsWith('/kiosk/'); }
  openTabletView(): void { window.open('/kiosk/face-attendance', '_blank', 'noopener'); }
  private stream: MediaStream | null = null;
  private scanInterval: ReturnType<typeof setInterval> | null = null;

  state = signal<KioskState>('loading');
  statusMsg = signal('Loading…');
  errorMsg = signal('');
  lastResult = signal<VerifyResult | null>(null);
  pendingCheckout = signal<{ employeeName: string; checkedInAt: Date; descriptor: number[] } | null>(null);
  now = signal(new Date());
  isFullscreen = signal(false);
  locationPermission = signal<'granted' | 'denied' | 'prompt' | 'unavailable'>('prompt');
  private clockTick: ReturnType<typeof setInterval> | null = null;
  private onFullscreenChange = () => this.isFullscreen.set(!!document.fullscreenElement);
  private lastCoords: { latitude: number; longitude: number } | null = null;
  private coordsWatcher: number | null = null;

  async ngOnInit(): Promise<void> {
    this.clockTick = setInterval(() => this.now.set(new Date()), 1000);
    document.addEventListener('fullscreenchange', this.onFullscreenChange);
    this.startLocationWatch();
    await this.loadModels();
    await this.startCamera();
    this.startScan();
  }

  ngOnDestroy(): void {
    this.stopCamera();
    if (this.scanInterval) clearInterval(this.scanInterval);
    if (this.clockTick) clearInterval(this.clockTick);
    if (this.coordsWatcher !== null) navigator.geolocation?.clearWatch(this.coordsWatcher);
    document.removeEventListener('fullscreenchange', this.onFullscreenChange);
    if (document.fullscreenElement) document.exitFullscreen().catch(() => {});
  }

  private startLocationWatch(): void {
    if (!navigator.geolocation) { this.locationPermission.set('unavailable'); return; }
    if (navigator.permissions) {
      navigator.permissions.query({ name: 'geolocation' }).then(s => {
        this.locationPermission.set(s.state as 'granted' | 'denied' | 'prompt');
        s.onchange = () => this.locationPermission.set(s.state as 'granted' | 'denied' | 'prompt');
      }).catch(() => {});
    }
    this.coordsWatcher = navigator.geolocation.watchPosition(
      (pos) => {
        this.locationPermission.set('granted');
        this.lastCoords = { latitude: pos.coords.latitude, longitude: pos.coords.longitude };
      },
      (err) => {
        if (err.code === GeolocationPositionError.PERMISSION_DENIED) {
          this.locationPermission.set('denied');
          this.lastCoords = null;
        }
      },
      { enableHighAccuracy: false, maximumAge: 60_000 },
    );
  }

  async toggleFullscreen(): Promise<void> {
    try {
      if (!document.fullscreenElement) {
        await document.documentElement.requestFullscreen();
      } else {
        await document.exitFullscreen();
      }
    } catch { /* browser may deny */ }
  }

  private async loadModels(): Promise<void> {
    try {
      if (typeof faceapi === 'undefined') throw new Error('face-api.js not loaded');
      const base = '/face-models';
      await faceapi.nets.tinyFaceDetector.loadFromUri(base);
      await faceapi.nets.faceLandmark68TinyNet.loadFromUri(base);
      await faceapi.nets.faceRecognitionNet.loadFromUri(base);
    } catch {
      this.state.set('error');
      this.statusMsg.set('Could not load face models.');
    }
  }

  private async startCamera(): Promise<void> {
    try {
      this.stream = await navigator.mediaDevices.getUserMedia({ video: { width: 640, height: 480 } });
      this.videoEl.nativeElement.srcObject = this.stream;
      this.state.set('ready');
      this.statusMsg.set('Look at the camera');
    } catch {
      this.state.set('error');
      this.statusMsg.set('Camera access denied.');
    }
  }

  private stopCamera(): void {
    this.stream?.getTracks().forEach((t) => t.stop());
    this.stream = null;
  }

  private startScan(): void {
    this.scanInterval = setInterval(() => {
      if (this.state() === 'ready' || this.state() === 'failed') this.scan();
    }, 2000);
  }

  private async scan(): Promise<void> {
    if (this.state() === 'scanning') return;
    this.state.set('scanning');
    this.statusMsg.set('Scanning…');

    try {
      const detection = await faceapi
        .detectSingleFace(this.videoEl.nativeElement, new faceapi.TinyFaceDetectorOptions())
        .withFaceLandmarks(true)
        .withFaceDescriptor();

      if (!detection) {
        this.state.set('ready');
        this.statusMsg.set('Look at the camera');
        return;
      }

      const descriptor = Array.from(detection.descriptor) as number[];
      // Preview first: identify without clocking
      const preview = await this.svc.verify(descriptor, 'face-kiosk', this.lastCoords?.latitude, this.lastCoords?.longitude, true);
      this.lastResult.set(preview);

      if (!preview.matched) {
        this.state.set('failed');
        this.statusMsg.set('Face not recognised');
        setTimeout(() => { this.state.set('ready'); this.statusMsg.set('Look at the camera'); }, 3000);
        return;
      }

      if (preview.checkedOut) {
        // Would check out → show confirmation modal
        this.pendingCheckout.set({
          employeeName: preview.employeeName!,
          checkedInAt: new Date(preview.checkedInAt!),
          descriptor,
        });
        this.state.set('confirm-checkout');
        this.statusMsg.set(`Confirm checkout — ${preview.employeeName}`);
        return;
      }

      // Would check in → proceed immediately
      await this.performClock(descriptor);
    } catch (err) {
      this.handleScanError(err);
    }
  }

  async confirmCheckout(): Promise<void> {
    const pending = this.pendingCheckout();
    if (!pending) return;
    this.pendingCheckout.set(null);
    this.state.set('scanning');
    try {
      await this.performClock(pending.descriptor);
    } catch (err) {
      this.handleScanError(err);
    }
  }

  cancelCheckout(): void {
    this.pendingCheckout.set(null);
    this.state.set('ready');
    this.statusMsg.set('Look at the camera');
  }

  private async performClock(descriptor: number[]): Promise<void> {
    const result = await this.svc.verify(descriptor, 'face-kiosk', this.lastCoords?.latitude, this.lastCoords?.longitude, false);
    this.lastResult.set(result);
    if (result.checkedOut) {
      this.state.set('checkout');
      this.statusMsg.set(`Goodbye, ${result.employeeName}!`);
    } else {
      this.state.set('checkin');
      this.statusMsg.set(`Welcome, ${result.employeeName}!`);
    }
    setTimeout(() => {
      this.state.set('ready');
      this.statusMsg.set('Look at the camera');
      this.lastResult.set(null);
    }, 4000);
  }

  private handleScanError(err: unknown): void {
    if (err instanceof HttpErrorResponse) {
      const msg: string = err.error?.error ?? err.error?.title ?? 'Check-in failed.';
      this.errorMsg.set(msg);
      this.state.set('denied');
      setTimeout(() => {
        this.state.set('ready');
        this.statusMsg.set('Look at the camera');
        this.errorMsg.set('');
      }, 5000);
    } else {
      this.state.set('ready');
      this.statusMsg.set('Look at the camera');
    }
  }

  checkoutDuration(): string {
    const p = this.pendingCheckout();
    if (!p) return '';
    const mins = Math.max(0, Math.round((Date.now() - p.checkedInAt.getTime()) / 60_000));
    return `${Math.floor(mins / 60)}h ${mins % 60}m`;
  }
}
