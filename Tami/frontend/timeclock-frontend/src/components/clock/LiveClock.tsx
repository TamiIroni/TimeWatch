import { useCurrentTime } from '../../hooks/useCurrentTime';

export function LiveClock() {
  const { displayTime, dstActive, source, error } = useCurrentTime();

  if (error) {
    return (
      <div className="live-clock live-clock--error">
        <span>Time service unavailable</span>
      </div>
    );
  }

  if (!displayTime) {
    return <div className="live-clock">Loading...</div>;
  }

  const timeStr = new Intl.DateTimeFormat('en-CH', {
    timeZone: 'Europe/Zurich',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hour12: false,
  }).format(displayTime);

  const dateStr = new Intl.DateTimeFormat('en-CH', {
    timeZone: 'Europe/Zurich',
    weekday: 'long',
    year: 'numeric',
    month: 'long',
    day: 'numeric',
  }).format(displayTime);

  return (
    <div className="live-clock">
      <div className="live-clock__time">{timeStr}</div>
      <div className="live-clock__date">{dateStr}</div>
      <div className="live-clock__meta">
        Europe/Zurich {dstActive ? 'CEST (UTC+2)' : 'CET (UTC+1)'}
        {source && <span className="live-clock__source"> · {source}</span>}
      </div>
    </div>
  );
}
