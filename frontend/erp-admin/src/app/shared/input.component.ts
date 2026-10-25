import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Component, forwardRef, input } from '@angular/core';

@Component({
  selector: 'app-input',
  standalone: true,
  host: { class: 'block' },
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => InputComponent), multi: true }],
  template: `
    <label class="block">
      @if (label()) {
        <span class="mb-1 block text-[11px] font-medium text-fg">
          {{ label() }}
          @if (required()) { <span class="text-danger">*</span> }
        </span>
      }
      @if (multiline()) {
        <textarea
          [placeholder]="placeholder()"
          [rows]="rows()"
          [value]="value"
          (input)="onInput($event)"
          (blur)="onTouched()"
          class="w-full resize-none rounded-xl border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg placeholder:text-fg-subtle transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10"
        ></textarea>
      } @else {
        <input
          [type]="type()"
          [placeholder]="placeholder()"
          [value]="value"
          [attr.list]="list() || null"
          (input)="onInput($event)"
          (blur)="onTouched()"
          class="w-full rounded-xl border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg placeholder:text-fg-subtle transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10"
        />
      }
    </label>
  `,
})
export class InputComponent implements ControlValueAccessor {
  label     = input<string>('');
  type      = input<string>('text');
  placeholder = input<string>('');
  required  = input(false);
  multiline = input(false);
  rows      = input(3);
  list      = input<string>('');

  value = '';
  private onChange: (v: string) => void = () => {};
  onTouched: () => void = () => {};

  writeValue(value: string): void { this.value = value ?? ''; }
  registerOnChange(fn: (v: string) => void): void { this.onChange = fn; }
  registerOnTouched(fn: () => void): void { this.onTouched = fn; }
  onInput(event: Event): void {
    this.value = (event.target as HTMLInputElement).value;
    this.onChange(this.value);
  }
}
