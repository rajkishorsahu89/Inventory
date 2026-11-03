import { Component, ElementRef, HostListener, OnDestroy, forwardRef, input, signal, computed, ViewChild } from '@angular/core';
import { ControlValueAccessor, FormsModule, NG_VALUE_ACCESSOR } from '@angular/forms';
import { IconComponent } from './icon.component';

export interface ComboboxOption {
  value: string;
  label: string;
  sublabel?: string;
}

@Component({
  selector: 'app-combobox',
  standalone: true,
  host: { class: 'block relative' },
  imports: [FormsModule, IconComponent],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => ComboboxComponent),
      multi: true,
    },
  ],
  template: `
    <label class="block">
      @if (label()) {
        <span class="mb-1 block text-[11px] font-medium text-fg">
          {{ label() }}
          @if (required()) { <span class="text-danger">*</span> }
        </span>
      }
    </label>

    <div class="relative">
      <!-- Trigger -->
      <div
        role="combobox"
        [attr.aria-expanded]="open()"
        (click)="toggle()"
        class="flex w-full cursor-pointer items-center justify-between rounded-xl border border-border bg-surface-hover px-3 py-1.5 text-[13px] transition-all duration-150 hover:border-border-strong"
        [class.border-primary]="open()"
        [class.ring-4]="open()"
        [class.ring-primary/10]="open()"
        [class.bg-surface]="open()"
      >
        @if (selectedOption(); as opt) {
          <span class="flex items-center gap-2 text-fg">
            {{ opt.label }}
            @if (opt.sublabel) {
              <span class="text-[11px] text-fg-subtle">{{ opt.sublabel }}</span>
            }
          </span>
        } @else {
          <span class="text-fg-subtle">{{ placeholder() }}</span>
        }
        <app-icon name="chevron-down" [size]="3.5" class="shrink-0 text-fg-subtle transition-transform" [class.rotate-180]="open()" />
      </div>

      <!-- Dropdown -->
      @if (open()) {
        <div class="absolute z-50 mt-1 w-full rounded-xl border border-border bg-surface shadow-lg">
          <!-- Search input -->
          <div class="border-b border-border px-2 py-2">
            <div class="flex items-center gap-2 rounded-lg bg-surface-hover px-2.5 py-1.5">
              <app-icon name="search" [size]="3.5" class="shrink-0 text-fg-subtle" />
              <input
                #searchInput
                type="text"
                [ngModel]="query()"
                (ngModelChange)="query.set($event)"
                placeholder="Search…"
                class="w-full bg-transparent text-[13px] text-fg placeholder:text-fg-subtle focus:outline-none"
              />
            </div>
          </div>

          <!-- Options list -->
          <div class="max-h-52 overflow-y-auto py-1">
            @if (filtered().length === 0) {
              <p class="px-3 py-2 text-[13px] text-fg-muted">No matches</p>
            }
            @for (opt of filtered(); track opt.value) {
              <div
                role="option"
                [attr.aria-selected]="opt.value === value()"
                (click)="select(opt)"
                class="flex cursor-pointer items-center justify-between px-3 py-2 text-[13px] hover:bg-surface-hover"
                [class.bg-primary-bg]="opt.value === value()"
              >
                <span class="font-medium text-fg">{{ opt.label }}</span>
                @if (opt.sublabel) {
                  <span class="ml-3 shrink-0 rounded bg-surface-hover px-1.5 py-0.5 text-[11px] font-mono text-fg-muted">{{ opt.sublabel }}</span>
                }
              </div>
            }
          </div>
        </div>
      }
    </div>
  `,
})
export class ComboboxComponent implements ControlValueAccessor, OnDestroy {
  label = input<string>('');
  options = input.required<ComboboxOption[]>();
  placeholder = input('Select…');
  required = input(false);

  readonly value = signal('');
  open = signal(false);
  query = signal('');

  private onChangeFn: (v: string) => void = () => {};
  onTouched: () => void = () => {};

  @ViewChild('searchInput') searchInputRef?: ElementRef<HTMLInputElement>;

  constructor(private readonly el: ElementRef) {}

  selectedOption = computed(() => this.options().find(o => o.value === this.value()) ?? null);

  filtered = computed(() => {
    const q = this.query().toLowerCase().trim();
    if (!q) return this.options();
    return this.options().filter(o =>
      o.label.toLowerCase().includes(q) || (o.sublabel?.toLowerCase().includes(q) ?? false)
    );
  });

  toggle(): void {
    this.open.update(v => !v);
    if (this.open()) {
      this.query.set('');
      setTimeout(() => this.searchInputRef?.nativeElement.focus(), 0);
    }
  }

  select(opt: ComboboxOption): void {
    this.value.set(opt.value);
    this.onChangeFn(opt.value);
    this.onTouched();
    this.open.set(false);
    this.query.set('');
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (!this.el.nativeElement.contains(event.target)) {
      this.open.set(false);
    }
  }

  writeValue(value: string): void { this.value.set(value ?? ''); }
  registerOnChange(fn: (v: string) => void): void { this.onChangeFn = fn; }
  registerOnTouched(fn: () => void): void { this.onTouched = fn; }

  ngOnDestroy(): void {}
}
