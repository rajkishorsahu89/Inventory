import { NgClass } from '@angular/common';
import { Component, EventEmitter, Input, Output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { Lead } from './lead.service';

export interface KanbanStatusChange {
  leadId: string;
  newStatus: string;
}

const COLUMNS: { status: string; tone: BadgeTone; accent: string }[] = [
  { status: 'New',          tone: 'neutral', accent: 'border-t-fg-muted/40' },
  { status: 'Contacted',    tone: 'primary',  accent: 'border-t-primary' },
  { status: 'Qualified',    tone: 'success',  accent: 'border-t-emerald-500' },
  { status: 'Unqualified',  tone: 'danger',   accent: 'border-t-red-500' },
];

@Component({
  selector: 'app-leads-kanban',
  standalone: true,
  imports: [NgClass, RouterLink, BadgeComponent],
  template: `
    <div class="flex gap-4 overflow-x-auto pb-4">
      @for (col of columns; track col.status) {
        <div class="flex w-64 flex-none flex-col gap-3">
          <!-- Column header -->
          <div class="flex items-center justify-between">
            <div class="flex items-center gap-2">
              <app-badge [tone]="col.tone">{{ col.status }}</app-badge>
              <span class="text-[12px] text-fg-muted">{{ columnLeads(col.status).length }}</span>
            </div>
          </div>

          <!-- Drop zone -->
          <div
            class="min-h-[200px] flex-1 space-y-2 rounded-[5px] border-2 border-dashed border-transparent p-1 transition-colors"
            [class.border-primary/40]="dragOverColumn() === col.status"
            [class.bg-primary/5]="dragOverColumn() === col.status"
            (dragover)="onDragOver($event, col.status)"
            (dragleave)="onDragLeave(col.status)"
            (drop)="onDrop($event, col.status)">

            @for (lead of columnLeads(col.status); track lead.id) {
              <div
                class="cursor-grab rounded-[5px] border border-border bg-surface p-3 shadow-[var(--shadow-xs)] transition-shadow hover:shadow-md active:cursor-grabbing"
                [class.opacity-50]="draggingId() === lead.id"
                draggable="true"
                (dragstart)="onDragStart($event, lead.id)"
                (dragend)="onDragEnd()">
                <a
                  [routerLink]="['/crm/leads', lead.id]"
                  class="block"
                  (click)="$event.stopPropagation()">
                  <p class="text-[13px] font-medium text-fg hover:text-primary">
                    {{ lead.firstName }} {{ lead.lastName }}
                  </p>
                </a>
                @if (lead.company) {
                  <p class="mt-0.5 text-[11px] text-fg-muted truncate">{{ lead.company }}</p>
                }
                @if (lead.email) {
                  <p class="mt-0.5 text-[11px] text-fg-muted truncate">{{ lead.email }}</p>
                }
                <div class="mt-2 flex items-center justify-between">
                  <span class="text-[11px] text-fg-muted">{{ lead.source }}</span>
                </div>
              </div>
            }

            @if (columnLeads(col.status).length === 0) {
              <div class="flex h-24 items-center justify-center rounded text-[12px] text-fg-muted">
                Drop here
              </div>
            }
          </div>
        </div>
      }

      <!-- Converted (read-only) -->
      <div class="flex w-64 flex-none flex-col gap-3 opacity-60">
        <div class="flex items-center gap-2">
          <app-badge tone="warning">Converted</app-badge>
          <span class="text-[12px] text-fg-muted">{{ columnLeads('Converted').length }}</span>
        </div>
        <div class="min-h-[200px] space-y-2 rounded-[5px] border border-dashed border-border p-1">
          @for (lead of columnLeads('Converted'); track lead.id) {
            <div class="rounded-[5px] border border-border bg-surface/60 p-3">
              <p class="text-[13px] font-medium text-fg">{{ lead.firstName }} {{ lead.lastName }}</p>
              @if (lead.company) {
                <p class="mt-0.5 text-[11px] text-fg-muted truncate">{{ lead.company }}</p>
              }
            </div>
          }
        </div>
      </div>
    </div>
  `,
})
export class LeadsKanbanComponent {
  @Input() leads: Lead[] = [];
  @Output() statusChange = new EventEmitter<KanbanStatusChange>();

  readonly columns = COLUMNS;
  draggingId = signal<string | null>(null);
  dragOverColumn = signal<string | null>(null);

  columnLeads(status: string): Lead[] {
    return this.leads.filter((l) => l.status === status);
  }

  onDragStart(event: DragEvent, leadId: string): void {
    this.draggingId.set(leadId);
    event.dataTransfer?.setData('text/plain', leadId);
  }

  onDragEnd(): void {
    this.draggingId.set(null);
    this.dragOverColumn.set(null);
  }

  onDragOver(event: DragEvent, status: string): void {
    event.preventDefault();
    this.dragOverColumn.set(status);
  }

  onDragLeave(status: string): void {
    if (this.dragOverColumn() === status) this.dragOverColumn.set(null);
  }

  onDrop(event: DragEvent, newStatus: string): void {
    event.preventDefault();
    this.dragOverColumn.set(null);
    const leadId = event.dataTransfer?.getData('text/plain');
    if (!leadId) return;
    const lead = this.leads.find((l) => l.id === leadId);
    if (!lead || lead.status === newStatus) return;
    this.statusChange.emit({ leadId, newStatus });
  }
}
