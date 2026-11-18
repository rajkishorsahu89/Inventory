import {
  Component, ElementRef, forwardRef, Input, ViewChild,
  AfterViewInit, OnDestroy, ChangeDetectionStrategy, ChangeDetectorRef, HostListener
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

const TEXT_COLORS = [
  '#111827','#374151','#6b7280','#ef4444','#f97316',
  '#eab308','#22c55e','#3b82f6','#8b5cf6','#ec4899',
  '#ffffff','#fef2f2','#fefce8','#f0fdf4','#eff6ff',
];

const HIGHLIGHT_COLORS = [
  'transparent',
  '#fef08a','#bbf7d0','#bfdbfe','#ddd6fe','#fecaca',
  '#fed7aa','#e9d5ff','#fbcfe8','#d1fae5','#cffafe',
];

@Component({
  selector: 'app-rich-text-editor',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{
    provide: NG_VALUE_ACCESSOR,
    useExisting: forwardRef(() => RichTextEditorComponent),
    multi: true,
  }],
  template: `
    <div class="rounded-xl border border-border bg-surface-hover transition-all duration-150 focus-within:border-primary focus-within:bg-surface focus-within:ring-4 focus-within:ring-primary/10">

      <!-- Toolbar -->
      <div class="flex flex-wrap items-center gap-0.5 border-b border-border px-2 py-1.5">

        <!-- Format -->
        <button type="button" (mousedown)="cmd($event,'bold')"         [class.rte-active]="st.bold"      title="Bold"    class="rte-btn font-bold text-[12px]">B</button>
        <button type="button" (mousedown)="cmd($event,'italic')"       [class.rte-active]="st.italic"    title="Italic"  class="rte-btn italic text-[12px]">I</button>
        <button type="button" (mousedown)="cmd($event,'underline')"    [class.rte-active]="st.underline" title="Underline" class="rte-btn underline text-[12px]">U</button>
        <div class="mx-1 h-4 w-px bg-border"></div>

        <!-- Text colour -->
        <div class="relative">
          <button type="button" (mousedown)="togglePicker($event,'text')" title="Text color" class="rte-btn flex-col gap-0.5 !w-auto px-1.5">
            <span class="text-[11px] font-semibold leading-none" [style.color]="currentTextColor">A</span>
            <span class="h-[3px] w-4 rounded-sm" [style.background]="currentTextColor"></span>
          </button>
          @if (openPicker === 'text') {
            <div class="rte-picker" (mousedown)="$event.stopPropagation()">
              <p class="mb-1.5 text-[10px] font-medium text-fg-muted">Text colour</p>
              <div class="grid grid-cols-5 gap-1">
                @for (c of textColors; track c) {
                  <button type="button" (click)="applyColor('foreColor', c)"
                    class="rte-swatch" [style.background]="c"
                    [class.rte-swatch-selected]="currentTextColor === c"
                    [style.border]="c === '#ffffff' ? '1px solid #e5e7eb' : '1px solid transparent'">
                  </button>
                }
              </div>
            </div>
          }
        </div>

        <!-- Highlight colour -->
        <div class="relative">
          <button type="button" (mousedown)="togglePicker($event,'highlight')" title="Highlight color" class="rte-btn flex-col gap-0.5 !w-auto px-1.5">
            <svg viewBox="0 0 14 14" width="13" height="13" fill="none"><rect x="2" y="2" width="10" height="8" rx="1" [attr.fill]="currentHighlight === 'transparent' ? 'none' : currentHighlight" stroke="currentColor" stroke-width="1.2"/><rect x="1" y="11" width="12" height="2" rx="0.5" [attr.fill]="currentHighlight === 'transparent' ? '#d1d5db' : currentHighlight"/></svg>
            <span class="h-[3px] w-4 rounded-sm" [style.background]="currentHighlight === 'transparent' ? '#d1d5db' : currentHighlight"></span>
          </button>
          @if (openPicker === 'highlight') {
            <div class="rte-picker" (mousedown)="$event.stopPropagation()">
              <p class="mb-1.5 text-[10px] font-medium text-fg-muted">Highlight colour</p>
              <div class="grid grid-cols-5 gap-1">
                @for (c of highlightColors; track c) {
                  <button type="button" (click)="applyHighlight(c)"
                    class="rte-swatch" [style.background]="c === 'transparent' ? 'white' : c"
                    [class.rte-swatch-selected]="currentHighlight === c"
                    [style.border]="c === 'transparent' ? '1px dashed #9ca3af' : '1px solid transparent'"
                    [title]="c === 'transparent' ? 'No highlight' : ''">
                    @if (c === 'transparent') { <span class="text-[8px] text-fg-muted leading-none">∅</span> }
                  </button>
                }
              </div>
            </div>
          }
        </div>

        <div class="mx-1 h-4 w-px bg-border"></div>

        <!-- Lists -->
        <button type="button" (mousedown)="cmd($event,'insertUnorderedList')" [class.rte-active]="st.ul" title="Bullet list" class="rte-btn">
          <svg viewBox="0 0 16 16" width="13" height="13" fill="none" stroke="currentColor" stroke-width="1.5"><circle cx="2" cy="4" r="1" fill="currentColor" stroke="none"/><line x1="5" y1="4" x2="14" y2="4"/><circle cx="2" cy="8" r="1" fill="currentColor" stroke="none"/><line x1="5" y1="8" x2="14" y2="8"/><circle cx="2" cy="12" r="1" fill="currentColor" stroke="none"/><line x1="5" y1="12" x2="14" y2="12"/></svg>
        </button>
        <button type="button" (mousedown)="cmd($event,'insertOrderedList')" [class.rte-active]="st.ol" title="Numbered list" class="rte-btn">
          <svg viewBox="0 0 16 16" width="13" height="13" fill="none" stroke="currentColor" stroke-width="1.5"><text x="1" y="5" font-size="4" fill="currentColor" stroke="none">1.</text><line x1="5" y1="4" x2="14" y2="4"/><text x="1" y="9" font-size="4" fill="currentColor" stroke="none">2.</text><line x1="5" y1="8" x2="14" y2="8"/><text x="1" y="13" font-size="4" fill="currentColor" stroke="none">3.</text><line x1="5" y1="12" x2="14" y2="12"/></svg>
        </button>
        <div class="mx-1 h-4 w-px bg-border"></div>

        <!-- Heading -->
        <select (mousedown)="$event.stopPropagation()" (change)="heading($any($event.target).value)"
          class="h-[26px] rounded-md border border-border bg-transparent px-1 text-[11px] text-fg cursor-pointer">
          <option value="">Paragraph</option>
          <option value="h2">Heading 1</option>
          <option value="h3">Heading 2</option>
          <option value="h4">Heading 3</option>
        </select>
        <div class="mx-1 h-4 w-px bg-border"></div>

        <!-- Indent -->
        <button type="button" (mousedown)="cmd($event,'outdent')" title="Decrease indent" class="rte-btn">
          <svg viewBox="0 0 16 16" width="13" height="13" fill="none" stroke="currentColor" stroke-width="1.5"><line x1="1" y1="4" x2="15" y2="4"/><polyline points="7,7 4,8.5 7,10" fill="none"/><line x1="6" y1="8.5" x2="15" y2="8.5"/><line x1="1" y1="12" x2="15" y2="12"/></svg>
        </button>
        <button type="button" (mousedown)="cmd($event,'indent')" title="Increase indent" class="rte-btn">
          <svg viewBox="0 0 16 16" width="13" height="13" fill="none" stroke="currentColor" stroke-width="1.5"><line x1="1" y1="4" x2="15" y2="4"/><polyline points="4,7 7,8.5 4,10" fill="none"/><line x1="6" y1="8.5" x2="15" y2="8.5"/><line x1="1" y1="12" x2="15" y2="12"/></svg>
        </button>
        <div class="mx-1 h-4 w-px bg-border"></div>

        <!-- Clear -->
        <button type="button" (mousedown)="cmd($event,'removeFormat')" title="Clear formatting" class="rte-btn text-[10px] font-medium">Tx</button>
      </div>

      <!-- Editable area -->
      <div #editor
        contenteditable="true"
        [attr.placeholder]="placeholder"
        (input)="onInput()"
        (keyup)="updateStates()"
        (mouseup)="updateStates()"
        (blur)="onTouched()"
        class="rte-body min-h-[140px] px-3 py-2.5 text-[13px] text-fg outline-none">
      </div>
    </div>
  `,
  styles: [`
    :host { display: block; }

    .rte-btn {
      display: inline-flex; align-items: center; justify-content: center;
      min-width: 26px; height: 26px; border-radius: 6px;
      color: #6b7280; cursor: pointer; border: none; background: transparent;
      transition: background 0.1s;
    }
    .rte-btn:hover { background: #e5e7eb; color: #111827; }
    .rte-active    { background: #eef2ff !important; color: #6366f1 !important; }

    .rte-picker {
      position: absolute; top: calc(100% + 4px); left: 0; z-index: 100;
      background: white; border: 1px solid #e5e7eb; border-radius: 10px;
      padding: 10px; box-shadow: 0 4px 16px rgba(0,0,0,.12); min-width: 140px;
    }

    .rte-swatch {
      width: 22px; height: 22px; border-radius: 4px; cursor: pointer;
      display: inline-flex; align-items: center; justify-content: center;
      transition: transform 0.1s;
    }
    .rte-swatch:hover         { transform: scale(1.2); }
    .rte-swatch-selected      { outline: 2px solid #6366f1; outline-offset: 1px; }

    /* Prose styles */
    .rte-body :deep(h2) { font-size: 1.1em; font-weight: 700; margin: 8px 0 3px; }
    .rte-body :deep(h3) { font-size: 1em;   font-weight: 700; margin: 6px 0 2px; }
    .rte-body :deep(h4) { font-size: .95em; font-weight: 600; margin: 4px 0 2px; }
    .rte-body :deep(ul) { list-style: disc;    padding-left: 1.4em; margin: 4px 0; }
    .rte-body :deep(ol) { list-style: decimal; padding-left: 1.4em; margin: 4px 0; }
    .rte-body :deep(li) { margin: 1px 0; }
    .rte-body :deep(p)  { margin: 2px 0; }
    .rte-body :deep(b), .rte-body :deep(strong) { font-weight: 700; }
    .rte-body :deep(i), .rte-body :deep(em)     { font-style: italic; }
    .rte-body :deep(u) { text-decoration: underline; }

    [contenteditable]:empty:before {
      content: attr(placeholder); color: #9ca3af; pointer-events: none;
    }
  `],
})
export class RichTextEditorComponent implements ControlValueAccessor, AfterViewInit, OnDestroy {
  @Input() placeholder = 'Enter notes, terms & conditions…';
  @ViewChild('editor') editorRef!: ElementRef<HTMLDivElement>;

  st = { bold: false, italic: false, underline: false, ul: false, ol: false };
  openPicker: 'text' | 'highlight' | null = null;
  currentTextColor  = '#111827';
  currentHighlight  = 'transparent';

  readonly textColors      = TEXT_COLORS;
  readonly highlightColors = HIGHLIGHT_COLORS;

  private savedRange: Range | null = null;
  private onChange: (v: string | null) => void = () => {};
  onTouched: () => void = () => {};

  constructor(private cdr: ChangeDetectorRef) {}

  ngAfterViewInit() {
    this.editorRef.nativeElement.addEventListener('paste', this.onPaste);
  }
  ngOnDestroy() {
    this.editorRef.nativeElement.removeEventListener('paste', this.onPaste);
  }

  @HostListener('document:mousedown', ['$event'])
  onDocClick(e: MouseEvent) {
    if (this.openPicker && !(e.target as HTMLElement).closest('.rte-picker')) {
      this.openPicker = null;
      this.cdr.markForCheck();
    }
  }

  private onPaste = (e: ClipboardEvent) => {
    e.preventDefault();
    const text = e.clipboardData?.getData('text/plain') ?? '';
    document.execCommand('insertText', false, text);
  };

  writeValue(value: string | null): void {
    if (this.editorRef) this.editorRef.nativeElement.innerHTML = value ?? '';
  }
  registerOnChange(fn: (v: string | null) => void) { this.onChange = fn; }
  registerOnTouched(fn: () => void) { this.onTouched = fn; }

  onInput() {
    const html = this.editorRef.nativeElement.innerHTML;
    this.onChange(!html || html === '<br>' ? null : html);
    this.updateStates();
  }

  cmd(e: MouseEvent, command: string) {
    e.preventDefault();
    this.editorRef.nativeElement.focus();
    document.execCommand(command, false);
    this.updateStates();
    this.onInput();
  }

  heading(tag: string) {
    this.editorRef.nativeElement.focus();
    document.execCommand('formatBlock', false, tag || 'p');
    this.updateStates();
    this.onInput();
  }

  togglePicker(e: MouseEvent, picker: 'text' | 'highlight') {
    e.preventDefault();
    e.stopPropagation();
    this.saveSelection();
    this.openPicker = this.openPicker === picker ? null : picker;
    this.cdr.markForCheck();
  }

  applyColor(command: string, color: string) {
    this.restoreSelection();
    document.execCommand(command, false, color);
    this.currentTextColor = color;
    this.openPicker = null;
    this.onInput();
    this.cdr.markForCheck();
  }

  applyHighlight(color: string) {
    this.restoreSelection();
    if (color === 'transparent') {
      document.execCommand('hiliteColor', false, 'transparent');
    } else {
      document.execCommand('hiliteColor', false, color);
    }
    this.currentHighlight = color;
    this.openPicker = null;
    this.onInput();
    this.cdr.markForCheck();
  }

  updateStates() {
    this.st = {
      bold:      document.queryCommandState('bold'),
      italic:    document.queryCommandState('italic'),
      underline: document.queryCommandState('underline'),
      ul:        document.queryCommandState('insertUnorderedList'),
      ol:        document.queryCommandState('insertOrderedList'),
    };
    this.cdr.markForCheck();
  }

  private saveSelection() {
    const sel = window.getSelection();
    if (sel && sel.rangeCount > 0) this.savedRange = sel.getRangeAt(0).cloneRange();
  }

  private restoreSelection() {
    this.editorRef.nativeElement.focus();
    if (this.savedRange) {
      const sel = window.getSelection();
      sel?.removeAllRanges();
      sel?.addRange(this.savedRange);
    }
  }
}
