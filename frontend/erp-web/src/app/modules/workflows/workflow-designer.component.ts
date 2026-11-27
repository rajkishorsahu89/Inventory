import {
  Component, OnInit, inject, signal, computed, HostListener,
  ElementRef, ViewChild,
} from '@angular/core';
import { CommonModule, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, ActivatedRoute, RouterModule } from '@angular/router';
import { WorkflowsService, WorkflowDefinition } from './workflows.service';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { RolesService } from '../organisation/roles/roles.service';

// ── Domain types ────────────────────────────────────────────────────────────

export type WFNodeType = 'trigger' | 'approval' | 'condition' | 'approved' | 'rejected';

export interface WFNode {
  id: string;
  type: WFNodeType;
  x: number;
  y: number;
  // trigger
  entityType: string;
  triggerCondition: string;
  triggerValue: number | null;
  // approval
  stepName: string;
  approverType: string;
  approverId: string;
  daysToRespond: number;
  isParallel: boolean;
  escalateTo: string;
  stepCondition: string;
  stepConditionValue: number | null;
}

export interface WFEdge {
  id: string;
  fromId: string;
  fromPort: 'out' | 'yes' | 'no';
  toId: string;
}

const BLANK: WFNode = {
  id: '', type: 'approval', x: 0, y: 0,
  entityType: 'SalesOrder', triggerCondition: 'Always', triggerValue: null,
  stepName: 'Approval', approverType: 'Role', approverId: '', daysToRespond: 3,
  isParallel: false, escalateTo: '', stepCondition: 'Always', stepConditionValue: null,
};

// ── Palette metadata ────────────────────────────────────────────────────────

export const PALETTE: { type: WFNodeType; label: string; desc: string; color: string }[] = [
  { type: 'trigger',   label: 'Trigger',     desc: 'Start event',       color: '#3b82f6' },
  { type: 'approval',  label: 'Approval',    desc: 'Approver step',     color: '#8b5cf6' },
  { type: 'condition', label: 'Decision',    desc: 'Branch condition',  color: '#f59e0b' },
  { type: 'approved',  label: 'Approved',    desc: 'Final — approved',  color: '#22c55e' },
  { type: 'rejected',  label: 'Rejected',    desc: 'Final — rejected',  color: '#ef4444' },
];

@Component({
  selector: 'app-workflow-designer',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, ButtonComponent, IconComponent, DecimalPipe],
  templateUrl: './workflow-designer.component.html',
})
export class WorkflowDesignerComponent implements OnInit {
  private svc    = inject(WorkflowsService);
  private router = inject(Router);
  private route  = inject(ActivatedRoute);
  private roles  = inject(RolesService);

  @ViewChild('svgEl') svgEl!: ElementRef<SVGSVGElement>;

  // ── Reactive state ──────────────────────────────────────────────────────
  nodes      = signal<WFNode[]>([]);
  edges      = signal<WFEdge[]>([]);
  selectedId = signal<string | null>(null);
  workflowName = signal('New Workflow');
  zoom       = signal(1);
  panX       = signal(120);
  panY       = signal(60);
  saving     = signal(false);
  loading    = signal(false);
  connecting = signal<{ fromId: string; fromPort: 'out'|'yes'|'no'; mx: number; my: number } | null>(null);

  // ── Derived ─────────────────────────────────────────────────────────────
  selectedNode = computed(() => {
    const id = this.selectedId();
    return id ? (this.nodes().find(n => n.id === id) ?? null) : null;
  });

  transform = computed(() =>
    `translate(${this.panX()},${this.panY()}) scale(${this.zoom()})`
  );

  gridOffset = computed(() => {
    const gs = 32 * this.zoom();
    return `translate(${this.panX() % gs},${this.panY() % gs}) scale(${this.zoom()})`;
  });

  readonly palette = PALETTE;

  roleOptions = signal<string[]>([]);

  // ── Drag state (plain — only used in event handlers, not template) ──────
  private dragNode: WFNode | null = null;
  private dragStartMouse = { x: 0, y: 0 };
  private dragStartPos   = { x: 0, y: 0 };
  private isPanning      = false;
  private panStart       = { mx: 0, my: 0, px: 0, py: 0 };
  private paletteDragType: WFNodeType | null = null;
  editId: string | null = null;

  // ── Lifecycle ───────────────────────────────────────────────────────────
  async ngOnInit() {
    const [orgRoles] = await Promise.all([
      this.roles.getRoles().catch(() => []),
    ]);
    this.roleOptions.set(orgRoles.map(r => r.name));

    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.editId = id;
      this.loading.set(true);
      try { this.loadDef(await this.svc.getDefinition(id)); }
      finally { this.loading.set(false); }
    } else {
      this.initNew();
    }
  }

  // ── Init helpers ─────────────────────────────────────────────────────────
  private initNew() {
    const t   = this.mkNode('trigger',   200, 300);
    const c   = this.mkNode('condition', 560, 300);
    const app = this.mkNode('approved',  780, 190);
    const rej = this.mkNode('rejected',  780, 410);
    this.nodes.set([t, c, app, rej]);
    this.edges.set([
      { id: 'e0', fromId: t.id,   fromPort: 'out', toId: c.id   },
      { id: 'e1', fromId: c.id,   fromPort: 'yes', toId: app.id },
      { id: 'e2', fromId: c.id,   fromPort: 'no',  toId: rej.id },
    ]);
  }

  private loadDef(def: WorkflowDefinition) {
    this.workflowName.set(def.name);
    const steps = def.steps ?? [];
    const nodes: WFNode[] = [];
    const edges: WFEdge[] = [];
    const Y = 300;
    let x = 160;

    const trig = this.mkNode('trigger', x, Y);
    trig.entityType       = def.entityType;
    trig.triggerCondition = def.triggerCondition;
    trig.triggerValue     = def.triggerValue;
    nodes.push(trig);
    let prevId: string = trig.id;
    let prevPort: 'out'|'yes'|'no' = 'out';

    for (let i = 0; i < steps.length; i++) {
      x += 180;
      const s  = steps[i];
      const sn = this.mkNode('approval', x, Y);
      sn.stepName          = s.stepName;
      sn.approverType      = s.approverType;
      sn.approverId        = s.approverId;
      sn.daysToRespond     = s.daysToRespond;
      sn.isParallel        = s.isParallel ?? false;
      sn.escalateTo        = s.escalateTo ?? '';
      sn.stepCondition     = s.stepCondition ?? 'Always';
      sn.stepConditionValue = s.stepConditionValue ?? null;
      nodes.push(sn);
      edges.push({ id: `e${i}`, fromId: prevId, fromPort: prevPort, toId: sn.id });
      prevId   = sn.id;
      prevPort = 'out';
    }

    x += 180;
    const cond = this.mkNode('condition', x, Y);
    nodes.push(cond);
    edges.push({ id: `ec`, fromId: prevId, fromPort: prevPort, toId: cond.id });

    const appr = this.mkNode('approved', x + 180, Y - 110);
    const rejn = this.mkNode('rejected', x + 180, Y + 110);
    nodes.push(appr, rejn);
    edges.push({ id: 'ey', fromId: cond.id, fromPort: 'yes', toId: appr.id });
    edges.push({ id: 'en', fromId: cond.id, fromPort: 'no',  toId: rejn.id });

    this.nodes.set(nodes);
    this.edges.set(edges);
    setTimeout(() => this.fitView(), 50);
  }

  private mkNode(type: WFNodeType, x: number, y: number): WFNode {
    return { ...BLANK, id: 'n-' + Date.now() + '-' + Math.random().toString(36).slice(2, 6), type, x, y };
  }

  // ── Canvas coordinate helpers ────────────────────────────────────────────
  private screenToCanvas(sx: number, sy: number) {
    const rect = this.svgEl?.nativeElement.getBoundingClientRect();
    if (!rect) return { x: sx, y: sy };
    return { x: (sx - rect.left - this.panX()) / this.zoom(), y: (sy - rect.top - this.panY()) / this.zoom() };
  }

  // ── Zoom & Pan ───────────────────────────────────────────────────────────
  onWheel(e: WheelEvent) {
    e.preventDefault();
    const rect = (e.currentTarget as SVGElement).getBoundingClientRect();
    const mx   = e.clientX - rect.left;
    const my   = e.clientY - rect.top;
    const f    = e.deltaY > 0 ? 0.88 : 1.12;
    const nz   = Math.max(0.15, Math.min(3, this.zoom() * f));
    const r    = nz / this.zoom();
    this.zoom.set(nz);
    this.panX.set(mx - r * (mx - this.panX()));
    this.panY.set(my - r * (my - this.panY()));
  }

  zoomIn()  { this.zoom.update(z => Math.min(3, +(z + 0.1).toFixed(2))); }
  zoomOut() { this.zoom.update(z => Math.max(0.15, +(z - 0.1).toFixed(2))); }

  fitView() {
    const ns = this.nodes();
    if (!ns.length) return;
    const xs   = ns.map(n => n.x);
    const ys   = ns.map(n => n.y);
    const pad  = 130;
    const minX = Math.min(...xs) - pad, maxX = Math.max(...xs) + pad;
    const minY = Math.min(...ys) - pad, maxY = Math.max(...ys) + pad;
    const rect = this.svgEl?.nativeElement.getBoundingClientRect();
    if (!rect) return;
    const z  = Math.min(1, Math.min(rect.width / (maxX - minX), rect.height / (maxY - minY)));
    this.zoom.set(+z.toFixed(3));
    this.panX.set((rect.width  - (minX + maxX) * z) / 2);
    this.panY.set((rect.height - (minY + maxY) * z) / 2);
  }

  // ── Canvas mouse ─────────────────────────────────────────────────────────
  onCanvasMd(e: MouseEvent) {
    if (e.button !== 0) return;
    const el = e.target as Element;
    if (el.closest('.wf-node') || el.closest('.wf-port')) return;
    this.isPanning  = true;
    this.panStart   = { mx: e.clientX, my: e.clientY, px: this.panX(), py: this.panY() };
    this.selectedId.set(null);
    this.connecting.set(null);
  }

  // ── Node drag ────────────────────────────────────────────────────────────
  onNodeMd(e: MouseEvent, node: WFNode) {
    e.stopPropagation();
    if (e.button !== 0) return;
    this.selectedId.set(node.id);
    this.dragNode       = node;
    this.dragStartMouse = { x: e.clientX, y: e.clientY };
    this.dragStartPos   = { x: node.x, y: node.y };
  }

  @HostListener('document:mousemove', ['$event'])
  onMm(e: MouseEvent) {
    if (this.isPanning) {
      this.panX.set(this.panStart.px + e.clientX - this.panStart.mx);
      this.panY.set(this.panStart.py + e.clientY - this.panStart.my);
    }
    if (this.dragNode) {
      const dx = (e.clientX - this.dragStartMouse.x) / this.zoom();
      const dy = (e.clientY - this.dragStartMouse.y) / this.zoom();
      const id = this.dragNode.id;
      this.nodes.update(ns => ns.map(n => n.id === id
        ? { ...n, x: this.dragStartPos.x + dx, y: this.dragStartPos.y + dy } : n));
    }
    if (this.connecting()) {
      const rect = this.svgEl?.nativeElement.getBoundingClientRect();
      if (rect) {
        const mx = e.clientX - rect.left;
        const my = e.clientY - rect.top;
        this.connecting.update(c => c ? { ...c, mx, my } : c);
      }
    }
  }

  @HostListener('document:mouseup')
  onMu() {
    this.dragNode  = null;
    this.isPanning = false;
  }

  @HostListener('document:keydown', ['$event'])
  onKey(e: KeyboardEvent) {
    if (e.key !== 'Delete' && e.key !== 'Backspace') return;
    const tag = (e.target as HTMLElement).tagName;
    if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') return;
    this.deleteSelected();
  }

  // ── Port connections ──────────────────────────────────────────────────────
  onOutPortMd(e: MouseEvent, nodeId: string, port: 'out'|'yes'|'no') {
    e.stopPropagation();
    e.preventDefault();
    const rect = this.svgEl?.nativeElement.getBoundingClientRect();
    this.connecting.set({ fromId: nodeId, fromPort: port,
      mx: e.clientX - (rect?.left ?? 0), my: e.clientY - (rect?.top ?? 0) });
  }

  onInPortMu(e: MouseEvent, nodeId: string) {
    e.stopPropagation();
    const c = this.connecting();
    if (!c || c.fromId === nodeId) { this.connecting.set(null); return; }
    const alreadyHasInput = this.edges().some(ed => ed.toId === nodeId);
    if (!alreadyHasInput) {
      this.edges.update(es => [...es, { id: 'e-' + Date.now(), fromId: c.fromId, fromPort: c.fromPort, toId: nodeId }]);
    }
    this.connecting.set(null);
  }

  onCanvasMu(e: MouseEvent) {
    if (this.connecting()) this.connecting.set(null);
  }

  // ── Palette drop ──────────────────────────────────────────────────────────
  onPaletteDragStart(type: WFNodeType) { this.paletteDragType = type; }
  onCanvasDragOver(e: DragEvent) { e.preventDefault(); if (e.dataTransfer) e.dataTransfer.dropEffect = 'copy'; }
  onCanvasDrop(e: DragEvent) {
    e.preventDefault();
    if (!this.paletteDragType) return;
    const pos = this.screenToCanvas(e.clientX, e.clientY);
    this.addNode(this.paletteDragType, pos.x, pos.y);
    this.paletteDragType = null;
  }

  addNode(type: WFNodeType, x?: number, y?: number) {
    if (x === undefined) {
      const cx = (-this.panX() + 500) / this.zoom() + (Math.random() * 40 - 20);
      const cy = (-this.panY() + 300) / this.zoom() + (Math.random() * 40 - 20);
      x = cx; y = cy;
    }
    const n = this.mkNode(type, x!, y!);
    this.nodes.update(ns => [...ns, n]);
    this.selectedId.set(n.id);
  }

  // ── Mutations ─────────────────────────────────────────────────────────────
  updateSelected(patch: Partial<WFNode>) {
    const id = this.selectedId();
    if (!id) return;
    this.nodes.update(ns => ns.map(n => n.id === id ? { ...n, ...patch } : n));
  }

  deleteSelected() {
    const id = this.selectedId();
    if (!id) return;
    this.nodes.update(ns => ns.filter(n => n.id !== id));
    this.edges.update(es => es.filter(e => e.fromId !== id && e.toId !== id));
    this.selectedId.set(null);
  }

  deleteEdge(id: string) { this.edges.update(es => es.filter(e => e.id !== id)); }

  // ── SVG geometry ─────────────────────────────────────────────────────────
  portPos(node: WFNode, port: 'in'|'out'|'yes'|'no') {
    const { x, y, type } = node;
    if (type === 'trigger')   return port === 'out' ? { x: x + 49, y } : { x: x - 49, y };
    if (type === 'approval')  return port === 'in'  ? { x: x - 84, y } : { x: x + 84, y };
    if (type === 'condition') {
      if (port === 'in')  return { x: x - 59, y };
      if (port === 'yes') return { x: x + 42, y: y - 42 };
      if (port === 'no')  return { x: x + 42, y: y + 42 };
    }
    // approved / rejected
    return port === 'in' ? { x: x - 67, y } : { x: x + 67, y };
  }

  edgePath(e: WFEdge): string {
    const fn = this.nodes().find(n => n.id === e.fromId);
    const tn = this.nodes().find(n => n.id === e.toId);
    if (!fn || !tn) return '';
    const fp = this.portPos(fn, e.fromPort);
    const tp = this.portPos(tn, 'in');
    return this.bez(fp.x, fp.y, tp.x, tp.y);
  }

  tempPath(): string {
    const c = this.connecting();
    if (!c) return '';
    const fn = this.nodes().find(n => n.id === c.fromId);
    if (!fn) return '';
    const fp = this.portPos(fn, c.fromPort);
    const tx = (c.mx - this.panX()) / this.zoom();
    const ty = (c.my - this.panY()) / this.zoom();
    return this.bez(fp.x, fp.y, tx, ty);
  }

  private bez(x1: number, y1: number, x2: number, y2: number): string {
    const d = Math.max(Math.abs(x2 - x1) * 0.55, 60);
    return `M${x1},${y1} C${x1+d},${y1} ${x2-d},${y2} ${x2},${y2}`;
  }

  diamondPts(x: number, y: number) {
    return `${x},${y-57} ${x+60},${y} ${x},${y+57} ${x-60},${y}`;
  }

  isSelected(id: string) { return this.selectedId() === id; }

  trackId(_: number, item: { id: string }) { return item.id; }

  truncate(s: string, max = 16) { return s.length > max ? s.slice(0, max) + '…' : s; }

  // ── Save ──────────────────────────────────────────────────────────────────
  async save() {
    const trigger = this.nodes().find(n => n.type === 'trigger');
    if (!trigger) { alert('A Trigger node is required.'); return; }

    const steps: { stepOrder: number; stepName: string; approverType: string; approverId: string; daysToRespond: number; isParallel: boolean; escalateTo: string | null; stepCondition: string | null; stepConditionValue: number | null }[] = [];
    const visited = new Set<string>();
    let cur = trigger.id;

    while (true) {
      if (visited.has(cur)) break;
      visited.add(cur);
      const edge = this.edges().find(e => e.fromId === cur && e.fromPort === 'out');
      if (!edge) break;
      const next = this.nodes().find(n => n.id === edge.toId);
      if (!next || next.type !== 'approval') break;
      steps.push({
        stepOrder: steps.length + 1,
        stepName: next.stepName || `Step ${steps.length + 1}`,
        approverType: next.approverType || 'Role',
        approverId: next.approverId || '',
        daysToRespond: next.daysToRespond || 3,
        isParallel: next.isParallel ?? false,
        escalateTo: next.escalateTo || null,
        stepCondition: next.stepCondition && next.stepCondition !== 'Always' ? next.stepCondition : null,
        stepConditionValue: next.stepConditionValue ?? null,
      });
      cur = next.id;
    }

    const req = { name: this.workflowName(), entityType: trigger.entityType,
      triggerCondition: trigger.triggerCondition, triggerValue: trigger.triggerValue ?? null, steps };

    this.saving.set(true);
    try {
      if (this.editId) await this.svc.update(this.editId, req);
      else await this.svc.create(req);
      this.router.navigate(['/workflows']);
    } finally { this.saving.set(false); }
  }
}
