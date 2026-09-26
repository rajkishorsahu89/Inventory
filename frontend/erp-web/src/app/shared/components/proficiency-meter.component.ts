import { Component, input } from '@angular/core';

const LEVELS: Record<string, number> = { Beginner: 1, Intermediate: 2, Advanced: 3, Expert: 4 };

// Filled dots share one color per proficiency — a quick "how far along" read
// without needing to parse the label text.
const DOT_CLASSES: Record<string, string> = {
  Beginner: 'bg-fg-subtle',
  Intermediate: 'bg-primary',
  Advanced: 'bg-accent',
  Expert: 'bg-success',
};

@Component({
  selector: 'app-proficiency-meter',
  standalone: true,
  template: `
    <span class="flex items-center gap-1" [attr.aria-label]="proficiency()" [title]="proficiency()">
      @for (level of [1, 2, 3, 4]; track level) {
        <span class="size-1.5 rounded-full" [class]="filledLevel() >= level ? dotClass() : 'bg-border'"></span>
      }
    </span>
  `,
})
export class ProficiencyMeterComponent {
  proficiency = input.required<string>();

  filledLevel(): number {
    return LEVELS[this.proficiency()] ?? 0;
  }

  dotClass(): string {
    return DOT_CLASSES[this.proficiency()] ?? 'bg-fg-subtle';
  }
}
