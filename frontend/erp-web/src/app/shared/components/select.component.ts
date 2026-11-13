import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Component, forwardRef, input } from '@angular/core';
import { IconComponent } from './icon.component';

export interface SelectOption {
  value: string;
  label: string;
}

@Component({
  selector: 'app-select',
  standalone: true,
  host: { class: 'block' },
  imports: [IconComponent],
  template: `
    <label class="block">
      @if (label()) {
        <span class="mb-1 block text-[11px] font-medium text-fg">
          {{ label() }}
          @if (required()) {
            <span class="text-danger">*</span>
          }
        </span>
      }
      <div class="relative">
        <select
          (change)="onChange($any($event.target).value); onTouched()"
          class="w-full appearance-none rounded-[3px] border border-border bg-surface-hover py-1.5 pl-3 pr-9 text-[13px] text-fg transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10"
        >
          @if (placeholder()) {
            <option value="" disabled hidden [selected]="value === ''">{{ placeholder() }}</option>
          }
          @for (option of options(); track option.value) {
            <option [value]="option.value" [selected]="option.value === value">{{ option.label }}</option>
          }
        </select>
        <app-icon name="chevron-down" [size]="3.5" class="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-fg-subtle" />
      </div>
    </label>
  `,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => SelectComponent),
      multi: true,
    },
  ],
})
export class SelectComponent implements ControlValueAccessor {
  label = input<string>('');
  placeholder = input<string>('');
  options = input.required<SelectOption[]>();
  required = input(false);

  value = '';
  private onChangeFn: (value: string) => void = () => {};
  onTouched: () => void = () => {};

  writeValue(value: string): void {
    this.value = value ?? '';
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChangeFn = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  onChange(value: string): void {
    this.value = value;
    this.onChangeFn(value);
  }
}
