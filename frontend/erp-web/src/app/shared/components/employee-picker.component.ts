import {
  Component, ElementRef, HostListener, OnDestroy, computed,
  forwardRef, input, signal, viewChild,
} from '@angular/core';
import { ControlValueAccessor, FormsModule, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Employee } from '../../modules/hr/employees/employee.service';
import { IconComponent } from './icon.component';

const AVATAR_COLORS = [
  '#4f46e5', '#0ea5e9', '#16a34a', '#d97706',
  '#db2777', '#7c3aed', '#059669', '#dc2626',
];

function avatarColor(name: string): string {
  let h = 0;
  for (let i = 0; i < name.length; i++) h = (h * 31 + name.charCodeAt(i)) >>> 0;
  return AVATAR_COLORS[h % AVATAR_COLORS.length];
}

function initials(firstName: string, lastName: string): string {
  return `${firstName.charAt(0)}${lastName.charAt(0)}`.toUpperCase();
}

@Component({
  selector: 'app-employee-picker',
  standalone: true,
  imports: [FormsModule, IconComponent],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => EmployeePickerComponent),
      multi: true,
    },
  ],
  host: { class: 'block relative' },
  template: `
    <label class="block">
      @if (label()) {
        <span class="mb-1 block text-[11px] font-medium text-fg">{{ label() }}</span>
      }

      <!-- Selected chip -->
      @if (selected(); as emp) {
        <div class="flex items-center gap-2 rounded-xl border border-border bg-surface-hover px-2.5 py-1.5 cursor-pointer hover:border-border-strong transition-colors"
             (click)="clear(); openDropdown()">
          <span class="flex size-6 shrink-0 items-center justify-center rounded-full text-[10px] font-bold text-white"
                [style.background]="colorOf(emp)">
            {{ initialsOf(emp) }}
          </span>
          <span class="flex-1 text-[13px] text-fg">{{ emp.firstName }} {{ emp.lastName }}</span>
          <button type="button" (click)="$event.stopPropagation(); clear()"
                  class="rounded p-0.5 text-fg-muted hover:text-danger">
            <app-icon name="x" [size]="3" />
          </button>
        </div>

      <!-- Search input -->
      } @else {
        <input #searchInput
          type="text"
          [placeholder]="placeholder()"
          [(ngModel)]="query"
          (focus)="openDropdown()"
          (input)="openDropdown()"
          class="w-full rounded-xl border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg placeholder:text-fg-subtle transition-all duration-150 hover:border-border-strong focus:border-primary focus:bg-surface focus:outline-none focus:ring-4 focus:ring-primary/10"
        />
      }
    </label>

    <!-- Dropdown -->
    @if (open()) {
      <div class="absolute z-50 mt-1 w-full rounded-xl border border-border bg-surface shadow-[var(--shadow-raised)] overflow-hidden">
        @if (filtered().length === 0) {
          <p class="px-4 py-3 text-[12px] text-fg-muted">No employees found.</p>
        } @else {
          <ul class="max-h-52 overflow-y-auto py-1">
            @for (emp of filtered(); track emp.id) {
              <li (mousedown)="select(emp)"
                  class="flex cursor-pointer items-center gap-3 px-3 py-2 hover:bg-surface-hover">
                <span class="flex size-7 shrink-0 items-center justify-center rounded-full text-[11px] font-bold text-white"
                      [style.background]="colorOf(emp)">
                  {{ initialsOf(emp) }}
                </span>
                <div class="min-w-0">
                  <p class="text-[13px] font-medium text-fg leading-none">{{ emp.firstName }} {{ emp.lastName }}</p>
                  @if (emp.designationName || emp.departmentName) {
                    <p class="mt-0.5 text-[11px] text-fg-muted truncate">
                      {{ emp.designationName }}{{ emp.designationName && emp.departmentName ? ' · ' : '' }}{{ emp.departmentName }}
                    </p>
                  }
                </div>
              </li>
            }
          </ul>
        }
      </div>
    }
  `,
})
export class EmployeePickerComponent implements ControlValueAccessor, OnDestroy {
  label = input<string>('Assigned to');
  placeholder = input<string>('Search employee…');
  employees = input<Employee[]>([]);

  query = '';
  open = signal(false);

  private _value = signal<string>('');
  private onChange: (v: string) => void = () => {};
  onTouched: () => void = () => {};

  selected = computed(() => {
    const v = this._value();
    if (!v) return null;
    return this.employees().find(
      (e) => `${e.firstName} ${e.lastName}` === v,
    ) ?? null;
  });

  filtered = computed(() => {
    const term = this.query.trim().toLowerCase();
    return this.employees()
      .filter((e) => e.status === 'Active')
      .filter((e) =>
        !term ||
        `${e.firstName} ${e.lastName} ${e.designationName ?? ''} ${e.departmentName ?? ''}`
          .toLowerCase()
          .includes(term),
      )
      .slice(0, 30);
  });

  colorOf(emp: Employee): string {
    return avatarColor(`${emp.firstName} ${emp.lastName}`);
  }

  initialsOf(emp: Employee): string {
    return initials(emp.firstName, emp.lastName);
  }

  openDropdown(): void {
    this.open.set(true);
  }

  select(emp: Employee): void {
    const name = `${emp.firstName} ${emp.lastName}`;
    this._value.set(name);
    this.onChange(name);
    this.query = '';
    this.open.set(false);
    this.onTouched();
  }

  clear(): void {
    this._value.set('');
    this.onChange('');
    this.query = '';
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(e: MouseEvent): void {
    if (!(e.target as HTMLElement).closest('app-employee-picker')) {
      this.open.set(false);
    }
  }

  writeValue(v: string): void {
    this._value.set(v ?? '');
  }

  registerOnChange(fn: (v: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  ngOnDestroy(): void {}
}
