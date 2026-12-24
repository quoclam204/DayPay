const zone = 'Asia/Ho_Chi_Minh';
export function todayVN(): string { const parts = new Intl.DateTimeFormat('en-US', { timeZone: zone, year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(new Date()); const get = (type: string) => parts.find(p => p.type === type)?.value || ''; return `${get('year')}-${get('month')}-${get('day')}`; }
export function dateVN(value: string | null | undefined): string { if (!value) return '—'; const [y, m, d] = value.slice(0, 10).split('-'); return `${d}/${m}/${y}`; }
export function money(value: number | string): string { const digits = String(value).replace(/\.0+$/, ''); return /^\d+$/.test(digits) ? `${digits.replace(/\B(?=(\d{3})+(?!\d))/g, '.')} đ` : '—'; }
export function monthLabel(year: number, month: number): string { return `Tháng ${month + 1}/${year}`; }
export function calendarDays(year: number, month: number): (string | null)[] {
  const offset = (new Date(year, month, 1).getDay() + 6) % 7;
  const count = new Date(year, month + 1, 0).getDate();
  return [...Array(offset).fill(null), ...Array.from({ length: count }, (_, i) => `${year}-${String(month + 1).padStart(2, '0')}-${String(i + 1).padStart(2, '0')}`)];
}
