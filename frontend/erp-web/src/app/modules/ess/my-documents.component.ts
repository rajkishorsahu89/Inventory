import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { Employee } from '../hr/employees/employee.service';
import { EmployeeDocument, EssService } from './ess.service';

@Component({
  selector: 'app-my-documents',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    PageHeaderComponent,
    SkeletonComponent,
  ],
  templateUrl: './my-documents.component.html',
})
export class MyDocumentsComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  profile = signal<Employee | null>(null);
  documents = signal<EmployeeDocument[]>([]);
  downloadingId = signal<string | null>(null);
  signingId = signal<string | null>(null);
  signatureDraft: Record<string, string> = {};

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
    } catch {
      this.profile.set(null);
    }

    if (this.profile()) {
      this.documents.set(await this.ess.getMyDocuments());
    }

    this.loading.set(false);
  }

  async download(document: EmployeeDocument): Promise<void> {
    this.downloadingId.set(document.id);
    try {
      await this.ess.downloadMyDocument(document);
    } catch {
      this.toast.error('Could not download this document.');
    } finally {
      this.downloadingId.set(null);
    }
  }

  async sign(document: EmployeeDocument): Promise<void> {
    const signatureName = (this.signatureDraft[document.id] ?? '').trim();
    if (!signatureName) return;

    this.signingId.set(document.id);
    try {
      await this.ess.signDocument(document.id, signatureName);
      this.documents.set(await this.ess.getMyDocuments());
      this.toast.success(`Signed ${document.fileName}.`);
    } catch {
      this.toast.error('Could not sign this document.');
    } finally {
      this.signingId.set(null);
    }
  }
}
