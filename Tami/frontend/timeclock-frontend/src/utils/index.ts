export function formatZurichTime(isoString: string): string {
  return new Intl.DateTimeFormat('en-CH', {
    timeZone: 'Europe/Zurich',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hour12: false,
  }).format(new Date(isoString));
}

export function formatZurichTimeShort(isoString: string): string {
  return new Intl.DateTimeFormat('en-CH', {
    timeZone: 'Europe/Zurich',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hour12: false,
  }).format(new Date(isoString));
}

export function formatDuration(minutes: number): string {
  const h = Math.floor(minutes / 60);
  const m = minutes % 60;
  if (h === 0) return `${m}m`;
  if (m === 0) return `${h}h`;
  return `${h}h ${m}m`;
}

export function isOvernightShift(clockIn: string, clockOut?: string): boolean {
  if (!clockOut) return false;
  const inDate = new Date(clockIn).toLocaleDateString('en-CH', { timeZone: 'Europe/Zurich' });
  const outDate = new Date(clockOut).toLocaleDateString('en-CH', { timeZone: 'Europe/Zurich' });
  return inDate !== outDate;
}

export function elapsedMinutes(since: string): number {
  return Math.floor((Date.now() - new Date(since).getTime()) / 60000);
}
