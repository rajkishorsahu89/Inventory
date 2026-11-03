import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Component, forwardRef, input } from '@angular/core';

@Component({
  selector: 'app-input',
  standalone: true,
  host: { class: 'block' },
  templateUrl: './input.component.html',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => InputComponent),
      multi: true,
    },
  ],
})
export class InputComponent implements ControlValueAccessor {
  label = input<string>('');
  type = input<string>('text');
  placeholder = input<string>('');
  required = input(false);
  multiline = input(false);
  rows = input(3);
  list = input<string>('');

  value = '';
  private onChange: (value: string) => void = () => {};
  onTouched: () => void = () => {};

  writeValue(value: string): void {
    // Always store as string so [value]="value" stays type-stable across CD cycles.
    this.value = value != null ? String(value) : '';
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  onInput(event: Event): void {
    const raw = (event.target as HTMLInputElement).value;
    this.value = raw;
    const emitted: string | number = this.type() === 'number' ? (raw === '' ? 0 : +raw) : raw;
    this.onChange(emitted as string);
  }
}
