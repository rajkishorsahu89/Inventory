import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MarketingService, AudienceSegment, AudienceSegmentMember } from './marketing.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { DatePipe } from '@angular/common';

@Component({
  selector: 'app-marketing-segments',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, ButtonComponent, CardComponent,
    SkeletonComponent, IconComponent, ModalComponent, TableToolbarComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Audience Segments" subtitle="Group contacts into segments for targeted campaigns.">
        <app-button (click)="openAdd()">
          <app-icon name="plus" [size]="3.5" /> New Segment
        </app-button>
      </app-page-header>

      <app-card>
        <app-table-toolbar [(searchValue)]="search" searchPlaceholder="Search segments…" [resultCount]="filtered().length" />
        @if (loading()) {
          <div class="p-5"><app-skeleton [rows]="4" /></div>
        } @else if (filtered().length === 0) {
          <div class="flex flex-col items-center justify-center py-16 text-center">
            <app-icon name="users" [size]="10" class="mb-3 text-fg-muted" />
            <p class="text-[14px] font-medium text-fg">{{ segments().length === 0 ? 'No segments yet' : 'No matches' }}</p>
            <p class="mt-1 text-[12px] text-fg-muted">{{ segments().length === 0 ? 'Create segments to target specific audiences in your campaigns.' : 'Try a different search.' }}</p>
          </div>
        } @else {
          <div class="overflow-x-auto">
            <table class="app-table">
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Description</th>
                  <th class="text-center">Members</th>
                  <th>Updated</th>
                  <th class="text-right">Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (s of filtered(); track s.id) {
                  <tr>
                    <td class="font-medium text-fg">{{ s.name }}</td>
                    <td class="text-fg-muted text-[12px] max-w-xs truncate">{{ s.description || '—' }}</td>
                    <td class="text-center">
                      <span class="inline-flex items-center rounded px-1.5 py-0.5 text-[10px] font-semibold bg-primary/10 text-primary">{{ s.memberCount }}</span>
                    </td>
                    <td class="text-fg-muted text-[12px]">{{ s.updatedAt | date:'dd MMM yyyy' }}</td>
                    <td class="text-right">
                      <div class="flex items-center justify-end gap-1">
                        <app-button variant="ghost" size="sm" (click)="openMembers(s)">
                          <app-icon name="users" [size]="3.5" />
                        </app-button>
                        <app-button variant="ghost" size="sm" (click)="openEdit(s)">
                          <app-icon name="edit" [size]="3.5" />
                        </app-button>
                        <app-button variant="ghost" size="sm" (click)="confirmDelete(s)">
                          <app-icon name="trash-2" [size]="3.5" class="text-danger" />
                        </app-button>
                      </div>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </app-card>
    </div>

    <!-- Add/Edit Modal -->
    @if (modalOpen()) {
      <app-modal [title]="editing() ? 'Edit Segment' : 'New Segment'" icon="users" (close)="modalOpen.set(false)" maxWidth="480px">
        <div class="space-y-4">
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Name *</label>
            <input type="text" [(ngModel)]="formName" placeholder="e.g. VIP Customers"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Description</label>
            <textarea [(ngModel)]="formDescription" rows="2" placeholder="Optional description…"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10 resize-none"></textarea>
          </div>
        </div>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="modalOpen.set(false)">Cancel</app-button>
          <app-button [loading]="saving()" [disabled]="saving() || !formName.trim()" (click)="save()">
            <app-icon name="check" [size]="3.5" /> {{ editing() ? 'Save Changes' : 'Create Segment' }}
          </app-button>
        </div>
      </app-modal>
    }

    <!-- Members Modal -->
    @if (membersSegment()) {
      <app-modal [title]="'Members — ' + membersSegment()!.name" icon="users" (close)="membersSegment.set(null)" maxWidth="560px">
        @if (membersLoading()) {
          <div class="py-6"><app-skeleton [rows]="3" /></div>
        } @else {
          <div class="mb-3 flex items-center justify-between">
            <p class="text-[12px] text-fg-muted">{{ members().length }} member{{ members().length !== 1 ? 's' : '' }}</p>
            <app-button size="sm" (click)="openAddMember()">
              <app-icon name="plus" [size]="3.5" /> Add Member
            </app-button>
          </div>
          @if (members().length === 0) {
            <p class="py-8 text-center text-[13px] text-fg-muted">No members yet. Add contacts to this segment.</p>
          } @else {
            <div class="max-h-64 overflow-y-auto">
              <table class="app-table">
                <thead><tr><th>Name</th><th>Phone</th></tr></thead>
                <tbody>
                  @for (m of members(); track m.id) {
                    <tr>
                      <td class="text-fg">{{ m.contactName }}</td>
                      <td class="text-fg-muted text-[12px]">{{ m.phone }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
          @if (addMemberOpen()) {
            <div class="mt-4 border-t border-border pt-4 space-y-3">
              <p class="text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Add Member</p>
              <div class="grid grid-cols-2 gap-3">
                <input type="text" [(ngModel)]="newMemberName" placeholder="Name"
                  class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
                <input type="text" [(ngModel)]="newMemberPhone" placeholder="Phone"
                  class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10" />
              </div>
              <div class="flex justify-end gap-2">
                <app-button variant="secondary" size="sm" (click)="addMemberOpen.set(false)">Cancel</app-button>
                <app-button size="sm" [loading]="addingMember()" [disabled]="addingMember() || !newMemberName.trim() || !newMemberPhone.trim()" (click)="addMember()">Add</app-button>
              </div>
            </div>
          }
        }
      </app-modal>
    }

    <!-- Delete Confirm -->
    @if (deleteTarget()) {
      <app-modal title="Delete Segment" icon="trash-2" (close)="deleteTarget.set(null)" maxWidth="380px">
        <p class="text-[13px] text-fg-muted">Delete <strong class="text-fg">{{ deleteTarget()!.name }}</strong> and all its members? This cannot be undone.</p>
        <div class="mt-5 flex justify-end gap-2">
          <app-button variant="secondary" (click)="deleteTarget.set(null)">Cancel</app-button>
          <app-button variant="danger" [loading]="deleting()" (click)="doDelete()">Delete</app-button>
        </div>
      </app-modal>
    }
  `,
})
export class MarketingSegmentsComponent implements OnInit {
  private svc = inject(MarketingService);
  private toast = inject(ToastService);

  segments = signal<AudienceSegment[]>([]);
  loading = signal(true);
  search = '';

  filtered = computed(() => {
    const q = this.search.toLowerCase();
    return this.segments().filter(s =>
      !q || s.name.toLowerCase().includes(q) || (s.description ?? '').toLowerCase().includes(q)
    );
  });

  modalOpen = signal(false);
  editing = signal<AudienceSegment | null>(null);
  formName = '';
  formDescription = '';
  saving = signal(false);

  deleteTarget = signal<AudienceSegment | null>(null);
  deleting = signal(false);

  membersSegment = signal<AudienceSegment | null>(null);
  members = signal<AudienceSegmentMember[]>([]);
  membersLoading = signal(false);
  addMemberOpen = signal(false);
  newMemberName = '';
  newMemberPhone = '';
  addingMember = signal(false);

  async ngOnInit() {
    try { this.segments.set(await this.svc.getSegments()); }
    catch { this.toast.error('Failed to load segments.'); }
    finally { this.loading.set(false); }
  }

  openAdd() {
    this.editing.set(null);
    this.formName = '';
    this.formDescription = '';
    this.modalOpen.set(true);
  }

  openEdit(s: AudienceSegment) {
    this.editing.set(s);
    this.formName = s.name;
    this.formDescription = s.description ?? '';
    this.modalOpen.set(true);
  }

  async save() {
    this.saving.set(true);
    try {
      const e = this.editing();
      if (e) {
        await this.svc.updateSegment(e.id, this.formName.trim(), this.formDescription.trim());
        this.toast.success('Segment updated.');
      } else {
        await this.svc.createSegment(this.formName.trim(), this.formDescription.trim());
        this.toast.success('Segment created.');
      }
      this.segments.set(await this.svc.getSegments());
      this.modalOpen.set(false);
    } catch { this.toast.error('Failed to save segment.'); }
    finally { this.saving.set(false); }
  }

  confirmDelete(s: AudienceSegment) { this.deleteTarget.set(s); }

  async doDelete() {
    const s = this.deleteTarget();
    if (!s) return;
    this.deleting.set(true);
    try {
      await this.svc.deleteSegment(s.id);
      this.toast.success('Segment deleted.');
      this.segments.set(this.segments().filter(x => x.id !== s.id));
      this.deleteTarget.set(null);
    } catch { this.toast.error('Failed to delete segment.'); }
    finally { this.deleting.set(false); }
  }

  async openMembers(s: AudienceSegment) {
    this.membersSegment.set(s);
    this.addMemberOpen.set(false);
    this.members.set([]);
    this.membersLoading.set(true);
    try { this.members.set(await this.svc.getSegmentMembers(s.id)); }
    catch { this.toast.error('Failed to load members.'); }
    finally { this.membersLoading.set(false); }
  }

  openAddMember() {
    this.newMemberName = '';
    this.newMemberPhone = '';
    this.addMemberOpen.set(true);
  }

  async addMember() {
    const seg = this.membersSegment();
    if (!seg) return;
    this.addingMember.set(true);
    try {
      const existing = this.members().map(m => ({ phone: m.phone, contactName: m.contactName, contactId: m.contactId }));
      await this.svc.setSegmentMembers(seg.id, [
        ...existing,
        { phone: this.newMemberPhone.trim(), contactName: this.newMemberName.trim() },
      ]);
      this.members.set(await this.svc.getSegmentMembers(seg.id));
      this.segments.set(await this.svc.getSegments());
      this.addMemberOpen.set(false);
      this.toast.success('Member added.');
    } catch { this.toast.error('Failed to add member.'); }
    finally { this.addingMember.set(false); }
  }
}
