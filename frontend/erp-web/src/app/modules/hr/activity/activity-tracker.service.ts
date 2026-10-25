import { Injectable, OnDestroy, inject, signal } from '@angular/core';
import { Router, NavigationEnd } from '@angular/router';
import { filter } from 'rxjs/operators';
import { ActivityService } from './activity.service';

const HEARTBEAT_INTERVAL_MS = 60_000;
const AW_SYNC_INTERVAL_MS = 30 * 60_000; // 30 min
const IDLE_THRESHOLD_MS = 120_000; // 2 min without mouse/key = idle

@Injectable({ providedIn: 'root' })
export class ActivityTrackerService implements OnDestroy {
  private readonly activityService = inject(ActivityService);
  private readonly router = inject(Router);

  private intervalId: ReturnType<typeof setInterval> | null = null;
  private awIntervalId: ReturnType<typeof setInterval> | null = null;
  private lastActivityAt = Date.now();
  private currentPage = '';

  readonly isActive = signal(false);
  readonly currentPageSignal = signal('');
  readonly currentApp = signal<string | null>(null);
  readonly currentWindow = signal<string | null>(null);

  start(): void {
    if (this.intervalId) return; // already running

    this.currentPage = this.router.url;
    this.router.events
      .pipe(filter(e => e instanceof NavigationEnd))
      .subscribe(e => { this.currentPage = (e as NavigationEnd).urlAfterRedirects; });

    document.addEventListener('mousemove', this.onActivity, { passive: true });
    document.addEventListener('keydown', this.onActivity, { passive: true });
    document.addEventListener('click', this.onActivity, { passive: true });
    document.addEventListener('scroll', this.onActivity, { passive: true });

    this.intervalId = setInterval(() => this.beat(), HEARTBEAT_INTERVAL_MS);

    // Sync from ActivityWatch immediately on start, then every 30 min.
    // Fails silently if ActivityWatch is not installed/running.
    this.activityService.syncFromActivityWatch().catch(() => {});
    this.awIntervalId = setInterval(
      () => this.activityService.syncFromActivityWatch().catch(() => {}),
      AW_SYNC_INTERVAL_MS
    );
  }

  stop(): void {
    if (this.intervalId) {
      clearInterval(this.intervalId);
      this.intervalId = null;
    }
    if (this.awIntervalId) {
      clearInterval(this.awIntervalId);
      this.awIntervalId = null;
    }
    document.removeEventListener('mousemove', this.onActivity);
    document.removeEventListener('keydown', this.onActivity);
    document.removeEventListener('click', this.onActivity);
    document.removeEventListener('scroll', this.onActivity);
  }

  ngOnDestroy(): void {
    this.stop();
  }

  private onActivity = (): void => {
    this.lastActivityAt = Date.now();
  };

  private beat(): void {
    const isActive = Date.now() - this.lastActivityAt < IDLE_THRESHOLD_MS;
    this.isActive.set(isActive);
    this.currentPageSignal.set(this.currentPage);
    this.activityService.getCurrentWindowActivity().then(win => {
      this.currentApp.set(win?.appName ?? null);
      this.currentWindow.set(win?.windowTitle ?? null);
      this.activityService.sendHeartbeat(isActive, this.currentPage, win?.appName, win?.windowTitle).catch(() => {});
    }).catch(() => {
      this.activityService.sendHeartbeat(isActive, this.currentPage).catch(() => {});
    });
  }
}
