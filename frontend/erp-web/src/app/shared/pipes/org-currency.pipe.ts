import { Pipe, PipeTransform, inject } from '@angular/core';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

@Pipe({ name: 'orgCurrency', standalone: true, pure: false })
export class OrgCurrencyPipe implements PipeTransform {
  private readonly currency = inject(OrgCurrencyService);

  transform(value: number | null | undefined, digitsInfo = '1.0-2'): string {
    if (value == null) return '';
    const sym = this.currency.symbol();
    const [minInt, minFrac, maxFrac] = this.parseDigitsInfo(digitsInfo);
    const formatted = new Intl.NumberFormat('en-IN', {
      minimumIntegerDigits: minInt,
      minimumFractionDigits: minFrac,
      maximumFractionDigits: maxFrac,
    }).format(value);
    return `${sym}${formatted}`;
  }

  private parseDigitsInfo(info: string): [number, number, number] {
    const m = info.match(/(\d+)\.(\d+)-(\d+)/);
    return m ? [+m[1], +m[2], +m[3]] : [1, 0, 2];
  }
}
