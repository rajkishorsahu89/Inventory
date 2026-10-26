import { Component, input, computed } from '@angular/core';
import { WorkflowDefinition } from './workflows.service';

type NodeType = 'start' | 'step' | 'decision' | 'approved' | 'rejected';
interface DiagramNode { type: NodeType; cx: number; cy: number; label: string; sublabel?: string; }

const MAIN_Y = 165;
const STEP_SPACING = 175;

@Component({
  selector: 'app-workflow-diagram',
  standalone: true,
  template: `
    @let L = layout();
    <div class="overflow-x-auto rounded-xl">
      <svg [attr.width]="L.width" [attr.height]="L.height"
           [attr.viewBox]="'0 0 '+L.width+' '+L.height"
           xmlns="http://www.w3.org/2000/svg">

        <!-- Background -->
        <rect width="100%" height="100%" fill="#0b1a3b" rx="14"/>

        <!-- Grid dots pattern -->
        <defs>
          <pattern id="dots" x="0" y="0" width="30" height="30" patternUnits="userSpaceOnUse">
            <circle cx="1.5" cy="1.5" r="1" fill="rgba(255,255,255,0.06)"/>
          </pattern>
          <marker id="wf-arrow" markerWidth="9" markerHeight="7" refX="8" refY="3.5" orient="auto">
            <polygon points="0 0, 9 3.5, 0 7" fill="rgba(255,255,255,0.7)"/>
          </marker>
        </defs>
        <rect width="100%" height="100%" fill="url(#dots)" rx="14"/>

        <!-- Edges -->
        @for (e of L.edges; track $index) {
          <path [attr.d]="e.d" stroke="rgba(255,255,255,0.55)" stroke-width="1.8" fill="none"
                [attr.marker-end]="e.arrow ? 'url(#wf-arrow)' : null"/>
        }

        <!-- Nodes -->
        @for (n of L.nodes; track $index) {

          @if (n.type === 'start') {
            <circle [attr.cx]="n.cx" [attr.cy]="n.cy" r="45"
                    fill="#1a3060" stroke="rgba(255,255,255,0.85)" stroke-width="2.5"/>
            <svg [attr.x]="n.cx-13" [attr.y]="n.cy-19" width="26" height="26" viewBox="0 0 24 24"
                 fill="none" stroke="white" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" overflow="visible">
              <rect x="3" y="4" width="18" height="18" rx="2" ry="2"/>
              <line x1="16" y1="2" x2="16" y2="6"/>
              <line x1="8" y1="2" x2="8" y2="6"/>
              <line x1="3" y1="10" x2="21" y2="10"/>
            </svg>
            <text [attr.x]="n.cx" [attr.y]="n.cy+22" text-anchor="middle"
                  fill="rgba(255,255,255,0.65)" font-size="10" font-family="system-ui,sans-serif">{{ n.label }}</text>
          }

          @if (n.type === 'step') {
            <rect [attr.x]="n.cx-65" [attr.y]="n.cy-40" width="130" height="80" rx="12"
                  fill="#1a3060" stroke="rgba(255,255,255,0.85)" stroke-width="2.5"/>
            <!-- Gears icon -->
            <svg [attr.x]="n.cx-12" [attr.y]="n.cy-35" width="24" height="24" viewBox="0 0 24 24"
                 fill="none" stroke="white" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" overflow="visible">
              <circle cx="12" cy="12" r="3"/>
              <path d="M19.4 15a1.65 1.65 0 00.33 1.82l.06.06a2 2 0 010 2.83 2 2 0 01-2.83 0l-.06-.06a1.65 1.65 0 00-1.82-.33 1.65 1.65 0 00-1 1.51V21a2 2 0 01-4 0v-.09A1.65 1.65 0 009 19.4a1.65 1.65 0 00-1.82.33l-.06.06a2 2 0 01-2.83-2.83l.06-.06A1.65 1.65 0 004.68 15a1.65 1.65 0 00-1.51-1H3a2 2 0 010-4h.09A1.65 1.65 0 004.6 9a1.65 1.65 0 00-.33-1.82l-.06-.06a2 2 0 012.83-2.83l.06.06A1.65 1.65 0 009 4.68a1.65 1.65 0 001-1.51V3a2 2 0 014 0v.09a1.65 1.65 0 001 1.51 1.65 1.65 0 001.82-.33l.06-.06a2 2 0 012.83 2.83l-.06.06A1.65 1.65 0 0019.4 9a1.65 1.65 0 001.51 1H21a2 2 0 010 4h-.09a1.65 1.65 0 00-1.51 1z"/>
            </svg>
            <text [attr.x]="n.cx" [attr.y]="n.cy+12" text-anchor="middle"
                  fill="white" font-size="12" font-weight="600" font-family="system-ui,sans-serif">{{ n.label }}</text>
            @if (n.sublabel) {
              <text [attr.x]="n.cx" [attr.y]="n.cy+27" text-anchor="middle"
                    fill="rgba(255,255,255,0.5)" font-size="9" font-family="system-ui,sans-serif">{{ n.sublabel }}</text>
            }
          }

          @if (n.type === 'decision') {
            <polygon [attr.points]="diamond(n.cx, n.cy)" fill="#1a3060" stroke="rgba(255,255,255,0.85)" stroke-width="2.5"/>
            <!-- Cross-arrow icon inside diamond -->
            <svg [attr.x]="n.cx-13" [attr.y]="n.cy-13" width="26" height="26" viewBox="0 0 24 24"
                 fill="none" stroke="white" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" overflow="visible">
              <line x1="12" y1="5" x2="12" y2="19"/>
              <line x1="5" y1="12" x2="19" y2="12"/>
              <polyline points="15 8 12 5 9 8"/>
              <polyline points="15 16 12 19 9 16"/>
            </svg>
          }

          @if (n.type === 'approved') {
            <rect [attr.x]="n.cx-60" [attr.y]="n.cy-32" width="120" height="64" rx="12"
                  fill="#1a3060" stroke="rgba(74,222,128,0.85)" stroke-width="2.5"/>
            <svg [attr.x]="n.cx-12" [attr.y]="n.cy-26" width="24" height="24" viewBox="0 0 24 24"
                 fill="none" stroke="rgba(74,222,128,0.95)" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" overflow="visible">
              <polyline points="20 6 9 17 4 12"/>
            </svg>
            <text [attr.x]="n.cx" [attr.y]="n.cy+18" text-anchor="middle"
                  fill="rgba(74,222,128,0.95)" font-size="12" font-weight="600" font-family="system-ui,sans-serif">Approved</text>
          }

          @if (n.type === 'rejected') {
            <rect [attr.x]="n.cx-60" [attr.y]="n.cy-32" width="120" height="64" rx="12"
                  fill="#1a3060" stroke="rgba(248,113,113,0.85)" stroke-width="2.5"/>
            <svg [attr.x]="n.cx-12" [attr.y]="n.cy-26" width="24" height="24" viewBox="0 0 24 24"
                 fill="none" stroke="rgba(248,113,113,0.95)" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" overflow="visible">
              <line x1="18" y1="6" x2="6" y2="18"/>
              <line x1="6" y1="6" x2="18" y2="18"/>
            </svg>
            <text [attr.x]="n.cx" [attr.y]="n.cy+18" text-anchor="middle"
                  fill="rgba(248,113,113,0.95)" font-size="12" font-weight="600" font-family="system-ui,sans-serif">Rejected</text>
          }

        }
      </svg>
    </div>
  `
})
export class WorkflowDiagramComponent {
  def = input.required<WorkflowDefinition>();

  layout = computed(() => {
    const d = this.def();
    const steps = d.steps ?? [];
    const nodes: DiagramNode[] = [];
    const edges: { d: string; arrow: boolean }[] = [];

    let x = 95;
    nodes.push({ type: 'start', cx: x, cy: MAIN_Y, label: d.entityType });
    let rightEdge = x + 47;

    for (const s of steps) {
      x += STEP_SPACING;
      edges.push({ d: `M${rightEdge},${MAIN_Y} L${x - 67},${MAIN_Y}`, arrow: true });
      nodes.push({ type: 'step', cx: x, cy: MAIN_Y, label: s.stepName, sublabel: this.truncate(s.approverId) });
      rightEdge = x + 67;
    }

    // Decision
    x += STEP_SPACING;
    edges.push({ d: `M${rightEdge},${MAIN_Y} L${x - 57},${MAIN_Y}`, arrow: true });
    const decX = x;
    nodes.push({ type: 'decision', cx: decX, cy: MAIN_Y, label: '' });

    // Branch junction
    const midX = decX + 95;
    const outX = decX + 215;
    const approvedY = MAIN_Y - 105;
    const rejectedY = MAIN_Y + 105;

    // Shared horizontal segment (no arrow) + vertical + horizontal to each box
    edges.push({ d: `M${decX + 58},${MAIN_Y} L${midX},${MAIN_Y}`, arrow: false });
    edges.push({ d: `M${midX},${MAIN_Y} L${midX},${approvedY} L${outX - 62},${approvedY}`, arrow: true });
    edges.push({ d: `M${midX},${MAIN_Y} L${midX},${rejectedY} L${outX - 62},${rejectedY}`, arrow: true });

    nodes.push({ type: 'approved', cx: outX, cy: approvedY, label: 'Approved' });
    nodes.push({ type: 'rejected', cx: outX, cy: rejectedY, label: 'Rejected' });

    return {
      nodes,
      edges,
      width: outX + 80,
      height: rejectedY + 55,
    };
  });

  diamond(cx: number, cy: number) {
    return `${cx},${cy - 53} ${cx + 58},${cy} ${cx},${cy + 53} ${cx - 58},${cy}`;
  }

  truncate(s: string, max = 18) {
    return s.length > max ? s.slice(0, max) + '…' : s;
  }
}
