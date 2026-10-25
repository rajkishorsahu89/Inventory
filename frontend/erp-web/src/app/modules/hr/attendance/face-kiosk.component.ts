import { Component, ElementRef, OnDestroy, OnInit, ViewChild, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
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

type KioskState = 'loading' | 'ready' | 'scanning' | 'checkin' | 'checkout' | 'failed' | 'error';

@Component({
  selector: 'app-face-kiosk',
  standalone: true,
  imports: [DatePipe, IconComponent],
  templateUrl: './face-kiosk.component.html',
})
export class FaceKioskComponent implements OnInit, OnDestroy {
  @ViewChild('videoEl') videoEl!: ElementRef<HTMLVideoElement>;

  private readonly svc = inject(FaceAttendanceService);
  private stream: MediaStream | null = null;
  private scanInterval: ReturnType<typeof setInterval> | null = null;

  state = signal<KioskState>('loading');
  statusMsg = signal('Loading…');
  lastResult = signal<VerifyResult | null>(null);
  now = signal(new Date());
  isFullscreen = signal(false);
  private clockTick: ReturnType<typeof setInterval> | null = null;
  private onFullscreenChange = () => this.isFullscreen.set(!!document.fullscreenElement);

  async ngOnInit(): Promise<void> {
    this.clockTick = setInterval(() => this.now.set(new Date()), 1000);
    document.addEventListener('fullscreenchange', this.onFullscreenChange);
    await this.loadModels();
    await this.startCamera();
    this.startScan();
  }

  ngOnDestroy(): void {
    this.stopCamera();
    if (this.scanInterval) clearInterval(this.scanInterval);
    if (this.clockTick) clearInterval(this.clockTick);
    document.removeEventListener('fullscreenchange', this.onFullscreenChange);
    if (document.fullscreenElement) document.exitFullscreen().catch(() => {});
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
      const result = await this.svc.verify(descriptor);
      this.lastResult.set(result);

      if (result.matched) {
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
      } else {
        this.state.set('failed');
        this.statusMsg.set('Face not recognised');
        setTimeout(() => {
          this.state.set('ready');
          this.statusMsg.set('Look at the camera');
        }, 3000);
      }
    } catch {
      this.state.set('ready');
    }
  }
}
