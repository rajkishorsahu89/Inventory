import { Component, ElementRef, OnDestroy, AfterViewInit, ViewChild, inject, signal, computed } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { CardComponent } from '../../../shared/components/card.component';
import { FaceAttendanceService, EnrolledFace } from './face-attendance.service';
import { RolesService } from '../../organisation/roles/roles.service';
import { UsersService, OrgUser } from '../../organisation/users/users.service';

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

interface SimpleEmployee { id: string; firstName: string; lastName: string; }

@Component({
  selector: 'app-face-enroll',
  standalone: true,
  imports: [DatePipe, FormsModule, IconComponent, PageHeaderComponent, CardComponent],
  templateUrl: './face-enroll.component.html',
})
export class FaceEnrollComponent implements AfterViewInit, OnDestroy {
  @ViewChild('videoEl') videoEl!: ElementRef<HTMLVideoElement>;
  @ViewChild('canvasEl') canvasEl!: ElementRef<HTMLCanvasElement>;

  private readonly svc = inject(FaceAttendanceService);
  private readonly http = inject(HttpClient);
  private readonly rolesSvc = inject(RolesService);
  private readonly usersSvc = inject(UsersService);
  private stream: MediaStream | null = null;

  // ── Kiosk setup wizard ──────────────────────────────────────────────────
  kioskRoleId = signal<string | null>(null);
  kioskRoleReady = signal(false);   // role exists + has Attendance.CheckIn
  setupBusy = signal(false);
  setupError = signal('');
  setupDone = signal(false);        // account created successfully this session
  kioskEmail = signal('kiosk@company.com');
  kioskFirstName = signal('Kiosk');
  kioskLastName = signal('Account');
  kioskPassword = signal('');
  kioskUsers = signal<OrgUser[]>([]);

  modelsLoaded = signal(false);
  modelsError = signal(false);
  cameraReady = signal(false);
  capturing = signal(false);
  captureSuccess = signal(false);
  captureError = signal('');
  statusMsg = signal('Starting up…');

  enrolled = signal<EnrolledFace[]>([]);
  employees = signal<SimpleEmployee[]>([]);
  selectedEmployeeId = signal('');
  deletingId = signal<string | null>(null);
  confirmDeleteId = signal<string | null>(null);

  dropdownOpen = signal(false);
  empSearch = signal('');

  filteredEmployees = computed(() => {
    const q = this.empSearch().toLowerCase();
    if (!q) return this.employees();
    return this.employees().filter(e =>
      `${e.firstName} ${e.lastName}`.toLowerCase().includes(q)
    );
  });

  selectedEmployee = computed(() =>
    this.employees().find(e => e.id === this.selectedEmployeeId()) ?? null
  );

  selectedEmployeeName = computed(() => {
    const emp = this.selectedEmployee();
    return emp ? `${emp.firstName} ${emp.lastName}` : '';
  });

  async ngAfterViewInit(): Promise<void> {
    await Promise.all([
      this.startCamera(),
      this.loadEnrolled(),
      this.loadEmployees(),
      this.checkKioskRole(),
      this.loadKioskUsers(),
    ]);
    await this.loadModels();
  }

  ngOnDestroy(): void {
    this.stopCamera();
  }

  private ensureFaceApi(): void {
    if (typeof faceapi === 'undefined') {
      throw new Error('face-api.js not loaded — /assets/face-api.min.js failed to load.');
    }
  }

  private async loadModels(): Promise<void> {
    this.statusMsg.set('Loading face models (first load ~6 MB)…');
    try {
      this.ensureFaceApi();
      const base = '/face-models';
      await faceapi.nets.tinyFaceDetector.loadFromUri(base);
      await faceapi.nets.faceLandmark68TinyNet.loadFromUri(base);
      await faceapi.nets.faceRecognitionNet.loadFromUri(base);
      this.modelsLoaded.set(true);
      this.statusMsg.set('Ready — select an employee and click Capture.');
    } catch {
      this.modelsError.set(true);
      this.statusMsg.set('Could not load face models. Check network and reload.');
    }
  }

  async startCamera(): Promise<void> {
    this.statusMsg.set('Requesting camera…');
    try {
      this.stream = await navigator.mediaDevices.getUserMedia({ video: { width: 640, height: 480 } });
      this.videoEl.nativeElement.srcObject = this.stream;
      this.cameraReady.set(true);
    } catch {
      this.statusMsg.set('Camera access denied. Allow camera permission and reload.');
    }
  }

  stopCamera(): void {
    this.stream?.getTracks().forEach((t) => t.stop());
    this.stream = null;
    this.cameraReady.set(false);
  }

  async capture(): Promise<void> {
    if (!this.selectedEmployeeId()) { this.captureError.set('Select an employee first.'); return; }
    if (!this.modelsLoaded()) { this.captureError.set('Models still loading — wait a moment.'); return; }
    if (!this.cameraReady()) { this.captureError.set('Camera not ready.'); return; }
    if (typeof faceapi === 'undefined') { this.captureError.set('face-api.js not loaded — check console.'); return; }

    this.capturing.set(true);
    this.captureError.set('');
    this.captureSuccess.set(false);

    try {
      const detection = await faceapi
        .detectSingleFace(this.videoEl.nativeElement, new faceapi.TinyFaceDetectorOptions())
        .withFaceLandmarks(true)
        .withFaceDescriptor();

      if (!detection) {
        this.captureError.set('No face detected. Look directly at the camera and try again.');
        return;
      }

      const descriptor = Array.from(detection.descriptor) as number[];
      await this.svc.enroll(this.selectedEmployeeId(), descriptor);

      this.captureSuccess.set(true);
      this.statusMsg.set('Enrolled successfully.');
      await this.loadEnrolled();
    } catch (err) {
      console.error('[FaceEnroll] capture error:', err);
      const e = err as { error?: { message?: string; title?: string }; message?: string };
      const msg = e?.error?.message ?? e?.error?.title ?? e?.message ?? 'Unknown error';
      this.captureError.set(msg);
    } finally {
      this.capturing.set(false);
    }
  }

  confirmDelete(employeeId: string): void {
    this.confirmDeleteId.set(employeeId);
  }

  cancelDelete(): void {
    this.confirmDeleteId.set(null);
  }

  async removeEnrollment(employeeId: string): Promise<void> {
    this.confirmDeleteId.set(null);
    this.deletingId.set(employeeId);
    try {
      await this.svc.deleteEnrollment(employeeId);
      await this.loadEnrolled();
    } finally {
      this.deletingId.set(null);
    }
  }

  enrolledFaceByConfirmId() {
    const id = this.confirmDeleteId();
    return id ? this.enrolled().find(f => f.employeeId === id) ?? null : null;
  }

  isEnrolled(employeeId: string): boolean {
    return this.enrolled().some((e) => e.employeeId === employeeId);
  }

  initials(firstName: string, lastName: string): string {
    return `${firstName.charAt(0)}${lastName.charAt(0)}`.toUpperCase();
  }

  selectEmployee(id: string): void {
    this.selectedEmployeeId.set(id);
    this.dropdownOpen.set(false);
    this.empSearch.set('');
    this.captureError.set('');
    this.captureSuccess.set(false);
  }

  private async checkKioskRole(): Promise<void> {
    try {
      const roles = await this.rolesSvc.getRoles();
      const kiosk = roles.find(r => r.name === 'Kiosk');
      if (kiosk) {
        this.kioskRoleId.set(kiosk.id);
        this.kioskRoleReady.set(kiosk.permissionCodes.includes('Attendance.CheckIn'));
      }
    } catch { /* non-critical */ }
  }

  async createKioskRole(): Promise<void> {
    this.setupBusy.set(true);
    this.setupError.set('');
    try {
      let roleId = this.kioskRoleId();
      if (!roleId) {
        roleId = await this.rolesSvc.createRole('Kiosk');
        this.kioskRoleId.set(roleId);
      }
      if (!this.kioskRoleReady()) {
        await this.rolesSvc.grantPermission(roleId, 'Attendance.CheckIn');
        this.kioskRoleReady.set(true);
      }
    } catch (err) {
      const e = err as { error?: { message?: string }; message?: string };
      this.setupError.set(e?.error?.message ?? e?.message ?? 'Failed to create role.');
    } finally {
      this.setupBusy.set(false);
    }
  }

  async createKioskAccount(): Promise<void> {
    if (!this.kioskPassword()) { this.setupError.set('Password is required.'); return; }
    this.setupBusy.set(true);
    this.setupError.set('');
    try {
      await this.usersSvc.invite({
        email: this.kioskEmail(),
        firstName: this.kioskFirstName(),
        lastName: this.kioskLastName(),
        password: this.kioskPassword(),
        role: 'Kiosk',
      });
      this.setupDone.set(true);
      await this.loadKioskUsers();
    } catch (err) {
      const e = err as { error?: { message?: string }; message?: string };
      this.setupError.set(e?.error?.message ?? e?.message ?? 'Failed to create account.');
    } finally {
      this.setupBusy.set(false);
    }
  }

  private async loadKioskUsers(): Promise<void> {
    try {
      const all = await this.usersSvc.getUsers();
      this.kioskUsers.set(all.filter(u => u.roleName === 'Kiosk'));
    } catch { /* non-critical */ }
  }

  private async loadEnrolled(): Promise<void> {
    try { this.enrolled.set(await this.svc.getEnrolled()); } catch { /* ignore */ }
  }

  private async loadEmployees(): Promise<void> {
    try {
      const list = await firstValueFrom(
        this.http.get<SimpleEmployee[]>('/api/hr/employees?pageSize=500')
      );
      this.employees.set(Array.isArray(list) ? list : []);
    } catch { /* ignore */ }
  }
}
