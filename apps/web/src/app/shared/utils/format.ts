const zar = new Intl.NumberFormat('en-ZA', {
  style: 'currency',
  currency: 'ZAR',
});
const dateTime = new Intl.DateTimeFormat('en-ZA', {
  dateStyle: 'medium',
  timeStyle: 'short',
  hour12: false,
});

/** Formats an amount as South African rand, for example `R 1 234,50`. */
export function formatZar(amount: number): string {
  return zar.format(amount);
}

/** Formats an ISO date string in en-ZA with a 24-hour clock. */
export function formatDateTime(iso: string): string {
  return dateTime.format(new Date(iso));
}
