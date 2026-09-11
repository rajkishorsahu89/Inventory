import { Pipe, PipeTransform } from '@angular/core';

// Backend statuses come through as raw PascalCase enum names (InProgress,
// OnLeave, NotStarted, ...). Splits them into readable words for display —
// purely cosmetic, never applied to values compared/sent back to the API.
@Pipe({ name: 'humanizeStatus', standalone: true })
export class HumanizeStatusPipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    if (!value) return '';
    return value.replace(/([a-z])([A-Z])/g, '$1 $2');
  }
}
