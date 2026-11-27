import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { AudienceSegment, ContactImport, MarketingService } from './marketing.service';

interface ParsedRow { phone: string; name: string; optedIn: boolean; valid: boolean; error?: string }

@Component({
  selector: 'app-marketing-contact-import',
  standalone: true,
  imports: [DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Contact Import" subtitle="Bulk-import contacts from CSV with dedup, opt-out handling and segment assignment." />

      <!-- Upload area -->
      <app-card>
        <div class="p-5">
          <p class="mb-3 text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">1. Upload CSV File</p>
          <div class="mb-4 rounded-[5px] border-2 border-dashed border-border p-8 text-center transition-colors hover:border-primary/50"
            [class.border-primary]="dragging()"
            (dragover)="$event.preventDefault(); dragging.set(true)"
            (dragleave)="dragging.set(false)"
            (drop)="onDrop($event)">
            <app-icon name="upload" [size]="8" class="mx-auto mb-2 text-fg-muted" />
            <p class="text-[13px] text-fg">Drag & drop a CSV file here, or</p>
            <label class="mt-2 inline-block cursor-pointer rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] font-medium text-fg hover:bg-primary/5 hover:border-primary/40">
              Browse file
              <input type="file" accept=".csv" class="hidden" (change)="onFile($event)" />
            </label>
            <p class="mt-2 text-[11px] text-fg-muted">Required columns: <code class="rounded bg-surface-hover px-1">phone</code>, <code class="rounded bg-surface-hover px-1">name</code>. Optional: <code class="rounded bg-surface-hover px-1">opted_in</code> (true/false)</p>
          </div>

          @if (rows().length > 0) {
            <div class="mb-4 grid grid-cols-3 gap-3 text-center text-[12px]">
              <div class="rounded-[5px] bg-emerald-500/10 py-2">
                <p class="text-xl font-bold text-emerald-600 dark:text-emerald-400">{{ validCount() }}</p>
                <p class="text-fg-muted">Valid</p>
              </div>
              <div class="rounded-[5px] bg-red-500/10 py-2">
                <p class="text-xl font-bold text-red-500">{{ rows().length - validCount() }}</p>
                <p class="text-fg-muted">Invalid</p>
              </div>
              <div class="rounded-[5px] bg-primary/10 py-2">
                <p class="text-xl font-bold text-primary">{{ rows().length }}</p>
                <p class="text-fg-muted">Total rows</p>
              </div>
            </div>

            <!-- Preview table -->
            <div class="mb-4 max-h-48 overflow-y-auto rounded-[5px] border border-border">
              <table class="w-full text-[12px]">
                <thead class="sticky top-0 border-b border-border bg-surface-hover">
                  <tr>
                    <th class="px-3 py-2 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">#</th>
                    <th class="px-3 py-2 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Phone</th>
                    <th class="px-3 py-2 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Name</th>
                    <th class="px-3 py-2 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Opted In</th>
                    <th class="px-3 py-2 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Status</th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-border">
                  @for (r of rows().slice(0, 20); track $index; let i = $index) {
                    <tr [class.bg-red-500/5]="!r.valid">
                      <td class="px-3 py-1.5 text-fg-muted">{{ i + 1 }}</td>
                      <td class="px-3 py-1.5 text-fg">{{ r.phone }}</td>
                      <td class="px-3 py-1.5 text-fg">{{ r.name }}</td>
                      <td class="px-3 py-1.5">
                        <span [class.text-emerald-600]="r.optedIn" [class.text-fg-muted]="!r.optedIn">{{ r.optedIn ? 'Yes' : 'No' }}</span>
                      </td>
                      <td class="px-3 py-1.5">
                        @if (r.valid) { <span class="text-emerald-600">✓</span> }
                        @else { <span class="text-red-500 text-[11px]">{{ r.error }}</span> }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }

          <div class="grid gap-4 sm:grid-cols-2">
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Target Segment (optional)</label>
              <select class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                [(ngModel)]="targetSegmentId">
                <option value="">No segment</option>
                @for (s of segments(); track s.id) {
                  <option [value]="s.id">{{ s.name }} ({{ s.memberCount }} members)</option>
                }
              </select>
            </div>
            <div class="flex items-end">
              <label class="flex cursor-pointer items-center gap-2 pb-1 text-[13px] text-fg">
                <input type="checkbox" class="h-4 w-4 accent-primary" [(ngModel)]="dedup" />
                Skip duplicate phone numbers
              </label>
            </div>
          </div>

          <div class="mt-4 flex justify-end">
            <app-button [loading]="importing()" [disabled]="validCount() === 0" (click)="runImport()">
              Import {{ validCount() }} Contacts
            </app-button>
          </div>
        </div>
      </app-card>

      <!-- Import history -->
      <div>
        <p class="mb-3 text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">Import History</p>
        @if (historyLoading()) {
          <app-skeleton [rows]="3" />
        } @else if (history().length === 0) {
          <p class="text-[13px] text-fg-muted">No imports yet.</p>
        } @else {
          <app-card>
            <div class="divide-y divide-border">
              @for (h of history(); track h.id) {
                <div class="flex items-center gap-4 px-5 py-3">
                  <app-icon name="file-text" [size]="4" class="shrink-0 text-fg-muted" />
                  <div class="min-w-0 flex-1">
                    <p class="text-[13px] font-medium text-fg">{{ h.fileName }}</p>
                    <p class="text-[11px] text-fg-muted">
                      {{ h.importedCount }}/{{ h.totalRows }} imported · {{ h.failedCount }} failed
                      @if (h.targetSegmentName) { · → {{ h.targetSegmentName }} }
                      · {{ h.createdAt | date:'d MMM yyyy, h:mm a' }}
                    </p>
                  </div>
                  <app-badge [tone]="historyTone(h.status)">{{ h.status }}</app-badge>
                </div>
              }
            </div>
          </app-card>
        }
      </div>
    </div>
  `,
})
export class MarketingContactImportComponent implements OnInit {
  private readonly svc = inject(MarketingService);
  private readonly toast = inject(ToastService);

  rows = signal<ParsedRow[]>([]);
  segments = signal<AudienceSegment[]>([]);
  history = signal<ContactImport[]>([]);
  historyLoading = signal(true);
  importing = signal(false);
  dragging = signal(false);
  targetSegmentId = '';
  dedup = true;

  validCount(): number { return this.rows().filter((r) => r.valid).length; }

  historyTone(s: string): BadgeTone {
    return s === 'Completed' ? 'success' : s === 'Failed' ? 'danger' : 'primary';
  }

  async ngOnInit() {
    try {
      const [segs, hist] = await Promise.all([this.svc.getSegments(), this.svc.getImportHistory()]);
      this.segments.set(segs);
      this.history.set(hist);
    } catch { /* ignore */ }
    finally { this.historyLoading.set(false); }
  }

  onDrop(e: DragEvent) {
    e.preventDefault();
    this.dragging.set(false);
    const file = e.dataTransfer?.files?.[0];
    if (file) this.parseCsv(file);
  }

  onFile(e: Event) {
    const file = (e.target as HTMLInputElement).files?.[0];
    if (file) this.parseCsv(file);
  }

  parseCsv(file: File) {
    const reader = new FileReader();
    reader.onload = (e) => {
      const text = e.target?.result as string;
      const lines = text.trim().split('\n');
      const header = lines[0].split(',').map((h) => h.trim().toLowerCase().replace(/['"]/g, ''));
      const phoneIdx = header.findIndex((h) => h === 'phone' || h === 'mobile' || h === 'number');
      const nameIdx = header.findIndex((h) => h === 'name' || h === 'contact' || h === 'full_name');
      const optIdx = header.findIndex((h) => h === 'opted_in' || h === 'optin' || h === 'opt_in');

      const parsed: ParsedRow[] = lines.slice(1).filter((l) => l.trim()).map((line) => {
        const cols = line.split(',').map((c) => c.trim().replace(/^["']|["']$/g, ''));
        const phone = phoneIdx >= 0 ? cols[phoneIdx] ?? '' : '';
        const name = nameIdx >= 0 ? cols[nameIdx] ?? '' : '';
        const optedIn = optIdx >= 0 ? ['true', '1', 'yes'].includes((cols[optIdx] ?? '').toLowerCase()) : true;
        const valid = /^\+?[0-9]{7,15}$/.test(phone.replace(/\s/g, ''));
        return { phone: phone.replace(/\s/g, ''), name, optedIn, valid, error: valid ? undefined : 'Invalid phone' };
      });
      this.rows.set(parsed);
    };
    reader.readAsText(file);
  }

  async runImport() {
    const valid = this.rows().filter((r) => r.valid);
    if (valid.length === 0) return;
    this.importing.set(true);
    try {
      const result = await this.svc.importContacts({
        contacts: valid.map((r) => ({ phone: r.phone, name: r.name, optedIn: r.optedIn })),
        targetSegmentId: this.targetSegmentId || null,
        dedup: this.dedup,
      });
      this.history.update((h) => [result, ...h]);
      this.rows.set([]);
      this.toast.success(`Imported ${result.importedCount} contacts.`);
    } catch { this.toast.error('Import failed.'); }
    finally { this.importing.set(false); }
  }
}
