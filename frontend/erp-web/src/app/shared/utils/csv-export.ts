// Client-side only — every caller already has the rows in memory (a list page's
// own signal), so there's no reason to round-trip through the backend just to
// format a CSV string. Rows are plain header->value objects so each page decides
// its own column set and labels without this file knowing about any domain type.
export function exportToCsv(filename: string, rows: Record<string, string | number>[]): void {
  if (rows.length === 0) return;

  const headers = Object.keys(rows[0]);
  const escape = (value: string | number): string => {
    const str = String(value);
    return /[",\r\n]/.test(str) ? `"${str.replace(/"/g, '""')}"` : str;
  };

  const lines = [headers.join(','), ...rows.map((row) => headers.map((h) => escape(row[h] ?? '')).join(','))];
  const blob = new Blob([lines.join('\r\n')], { type: 'text/csv;charset=utf-8;' });
  const url = URL.createObjectURL(blob);
  try {
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    link.click();
  } finally {
    URL.revokeObjectURL(url);
  }
}
