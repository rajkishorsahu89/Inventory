import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Component, forwardRef, input } from '@angular/core';

export interface SelectOption {
  value: string;
  label: string;
}

@Component({
  selector: 'app-select',
  standalone: true,
  template: `
    <label class="block">
      @if (label()) {
        <span class="mb-1.5 block text-sm font-medium text-fg">
          {{ label() }}
          @if (required()) {
            <span class="text-danger">*</span>
          }
        </span>
      }
      <select
        [value]="value"
        (change)="onChange($any($event.target).value); onTouched()"
        class="w-full rounded-xl border border-border bg-surface-hover px-3 py-2 text-sm text-fg transition-all duration-150 focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10"
      >
        @for (option of options(); track option.value) {
          <option [value]="option.value">{{ option.label }}</option>
        }
      </select>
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
