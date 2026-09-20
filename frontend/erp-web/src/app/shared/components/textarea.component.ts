import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Component, forwardRef, input } from '@angular/core';

// Every textarea in the app (compose email, template bodies, onboarding
// notes, ...) was a hand-rolled <textarea> with its own copy-pasted classes.
// One shared component so the field styling (radius, focus ring) stays in
// sync with app-input/app-select instead of drifting per usage.
@Component({
  selector: 'app-textarea',
  standalone: true,
  templateUrl: './textarea.component.html',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => TextareaComponent),
      multi: true,
    },
  ],
})
export class TextareaComponent implements ControlValueAccessor {
  label = input<string>('');
  placeholder = input<string>('');
  required = input(false);
  rows = input(4);
  monospace = input(false);

  value = '';
  private onChange: (value: string) => void = () => {};
  onTouched: () => void = () => {};

  writeValue(value: string): void {
    this.value = value ?? '';
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  onInput(event: Event): void {
    this.value = (event.target as HTMLTextAreaElement).value;
    this.onChange(this.value);
  }
}
