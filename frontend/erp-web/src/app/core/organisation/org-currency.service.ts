import { Injectable, computed, signal } from '@angular/core';

const CURRENCY_STORAGE_KEY = 'erp_org_currency';

export const CURRENCY_SYMBOLS: Record<string, string> = {
  USD: '$',   EUR: '€',   GBP: '£',   INR: '₹',   JPY: '¥',   CNY: '¥',
  AUD: 'A$',  CAD: 'C$',  CHF: 'CHF', HKD: 'HK$', SGD: 'S$',  NZD: 'NZ$',
  AED: 'د.إ', SAR: '﷼',  QAR: 'ر.ق', KWD: 'KD',  BHD: 'BD',  OMR: '﷼',
  MYR: 'RM',  IDR: 'Rp',  THB: '฿',   PHP: '₱',   VND: '₫',   KRW: '₩',
  TWD: 'NT$', PKR: '₨',   BDT: '৳',   LKR: 'Rs',  NPR: 'Rs',  MMK: 'K',
  KHR: '៛',   SEK: 'kr',  NOK: 'kr',  DKK: 'kr',  PLN: 'zł',  CZK: 'Kč',
  HUF: 'Ft',  RON: 'lei', BGN: 'лв',  HRK: 'kn',  RUB: '₽',   UAH: '₴',
  TRY: '₺',   MXN: 'MX$', BRL: 'R$',  ARS: '$',   CLP: '$',   COP: '$',
  PEN: 'S/',  ZAR: 'R',   NGN: '₦',   KES: 'KSh', GHS: '₵',   EGP: '£',
  MAD: 'MAD', ETB: 'Br',  TZS: 'TSh',
};

@Injectable({ providedIn: 'root' })
export class OrgCurrencyService {
  private readonly codeSignal = signal<string>(
    localStorage.getItem(CURRENCY_STORAGE_KEY) ?? 'INR'
  );

  readonly code = this.codeSignal.asReadonly();
  readonly symbol = computed(() => CURRENCY_SYMBOLS[this.codeSignal()] ?? this.codeSignal());

  set(code: string | null | undefined): void {
    const c = (code?.trim().toUpperCase()) || 'INR';
    localStorage.setItem(CURRENCY_STORAGE_KEY, c);
    this.codeSignal.set(c);
  }

  /** Abbreviated display: 1.2Cr / 4.5L / 12.3K / 999 — prefixed with the org currency symbol. */
  abbr(n: number): string {
    const sym = this.symbol();
    if (n >= 10_000_000) {
      const cr = n / 10_000_000;
      const s = cr >= 100 ? Math.round(cr).toLocaleString('en-IN') : cr.toFixed(1);
      return `${sym}${s}Cr`;
    }
    if (n >= 100_000) return `${sym}${(n / 100_000).toFixed(1)}L`;
    if (n >= 1_000)   return `${sym}${(n / 1_000).toFixed(0)}K`;
    return `${sym}${n.toFixed(0)}`;
  }
}
