interface Props {
  clockInTime: string;
  targetHours?: number;
}

const RADIUS = 54;
const CIRCUMFERENCE = 2 * Math.PI * RADIUS;

export function ShiftProgressRing({ clockInTime, targetHours = 8 }: Props) {
  const elapsedMs = Date.now() - new Date(clockInTime).getTime();
  const elapsedHours = elapsedMs / 3600000;
  const progress = Math.min(elapsedHours / targetHours, 1);
  const dashoffset = CIRCUMFERENCE * (1 - progress);

  const isOvertime = elapsedHours > targetHours;
  const isWarning = elapsedHours > targetHours * 0.9;

  const color = isOvertime ? '#ef4444' : isWarning ? '#f59e0b' : '#22c55e';

  const h = Math.floor(elapsedHours);
  const m = Math.floor((elapsedMs % 3600000) / 60000);
  const label = `${h}h ${m}m`;

  return (
    <div className="progress-ring">
      <svg width="128" height="128" viewBox="0 0 128 128">
        <circle cx="64" cy="64" r={RADIUS} fill="none" stroke="#e5e7eb" strokeWidth="8" />
        <circle
          cx="64"
          cy="64"
          r={RADIUS}
          fill="none"
          stroke={color}
          strokeWidth="8"
          strokeDasharray={CIRCUMFERENCE}
          strokeDashoffset={dashoffset}
          strokeLinecap="round"
          transform="rotate(-90 64 64)"
          style={{ transition: 'stroke-dashoffset 1s linear' }}
        />
        <text x="64" y="60" textAnchor="middle" fontSize="18" fontWeight="bold" fill={color}>
          {label}
        </text>
        <text x="64" y="78" textAnchor="middle" fontSize="11" fill="#6b7280">
          {isOvertime ? 'OVERTIME' : `of ${targetHours}h`}
        </text>
      </svg>
    </div>
  );
}
