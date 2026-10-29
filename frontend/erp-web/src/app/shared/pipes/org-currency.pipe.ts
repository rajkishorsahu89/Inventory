import { Pipe, PipeTransform, inject } from '@angular/core';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

@Pipe({ name: 'orgCurrency', standalone: true, pure: false })
export class OrgCurrencyPipe implements PipeTransform {
  private readonly currency = inject(OrgCurrencyService);

  transform(value: number | null | undefined, digitsInfo = '1.0-2', compact = false): string {
    if (value == null) return '';
    const sym = this.currency.symbol();
    if (compact) return sym + this.compactIndian(value);
    const [minInt, minFrac, maxFrac] = this.parseDigitsInfo(digitsInfo);
    const formatted = new Intl.NumberFormat('en-IN', {
      minimumIntegerDigits: minInt,
      minimumFractionDigits: minFrac,
      maximumFractionDigits: maxFrac,
    }).format(value);
    return `${sym}${formatted}`;
  }

  private compactIndian(value: number): string {
    const abs = Math.abs(value);
    const sign = value < 0 ? '-' : '';
    if (abs >= 1_00_00_000) return sign + (abs / 1_00_00_000).toFixed(abs >= 10_00_00_000 ? 1 : 2) + ' cr';
    if (abs >= 1_00_000)    return sign + (abs / 1_00_000).toFixed(abs >= 10_00_000 ? 1 : 2) + ' L';
    if (abs >= 1_000)       return sign + (abs / 1_000).toFixed(abs >= 10_000 ? 1 : 2) + 'k';
    return sign + Math.round(abs).toString();
  }

  private parseDigitsInfo(info: string): [number, number, number] {
    const m = info.match(/(\d+)\.(\d+)-(\d+)/);
    return m ? [+m[1], +m[2], +m[3]] : [1, 0, 2];
  }
}
