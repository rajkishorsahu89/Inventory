import { Component, computed, input } from '@angular/core';

const SIZE_CLASSES = {
  sm: 'size-7 text-[11px]',
  md: 'size-8 text-[11px]',
  lg: 'size-14 text-lg',
} as const;

// A single initials-chip identity treatment — three different one-off
// versions of this existed across employees/employee-detail/my-workspace
// before this (different size, different background, one even a gradient).
@Component({
  selector: 'app-avatar',
  standalone: true,
  template: `
    @if (photoUrl()) {
      <img
        [src]="photoUrl()"
        [alt]="name()"
        [class]="'inline-block shrink-0 rounded-full object-cover ' + sizeClasses()"
      />
    } @else {
      <span [class]="'inline-flex shrink-0 items-center justify-center rounded-full bg-primary-bg font-semibold text-primary ' + sizeClasses()">
        {{ initials() }}
      </span>
    }
  `,
})
export class AvatarComponent {
  name = input.required<string>();
  photoUrl = input<string | null>(null);
  size = input<keyof typeof SIZE_CLASSES>('md');

  initials = computed(() => {
    const parts = this.name().trim().split(/\s+/).filter(Boolean);
    const first = parts[0]?.[0] ?? '';
    const last = parts.length > 1 ? parts[parts.length - 1][0] : '';
    return (first + last).toUpperCase();
  });

  sizeClasses = computed(() => SIZE_CLASSES[this.size()]);
}
