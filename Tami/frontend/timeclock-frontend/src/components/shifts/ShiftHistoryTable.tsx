import type { Shift, Absence } from '../../types';
import { formatZurichTime, formatDuration, isOvernightShift } from '../../utils';

export type HistoryRow =
  | { kind: 'shift'; data: Shift }
  | { kind: 'absence'; data: Absence };

interface Props {
  rows: HistoryRow[];
  showEmployee?: boolean;
}

export function ShiftHistoryTable({ rows, showEmployee = false }: Props) {
  if (rows.length === 0) {
    return <p className="empty-state">No records found.</p>;
  }

  return (
    <div className="table-wrapper">
      <table className="table">
        <thead>
          <tr>
            {showEmployee && <th>Employee</th>}
            <th>Date</th>
            <th>Clock In</th>
            <th>Clock Out</th>
            <th>Duration</th>
            <th>Status</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => {
            if (row.kind === 'absence') {
              const a = row.data;
              const dateLabel = new Intl.DateTimeFormat('en-CH', {
                dateStyle: 'medium',
              }).format(new Date(a.date));
              const label = a.type === 'DayOff' ? '🏖 Day Off' : '🤒 Sick Day';
              const badgeClass = a.type === 'DayOff' ? 'badge--info' : 'badge--warning';
              return (
                <tr key={`absence-${a.absenceId}`} className="row--absence">
                  {showEmployee && <td>—</td>}
                  <td>{dateLabel}</td>
                  <td>—</td>
                  <td>—</td>
                  <td>{formatDuration(480)}</td>
                  <td>
                    <span className={`badge ${badgeClass}`}>{label}</span>
                  </td>
                </tr>
              );
            }

            const s = row.data;
            const overnight = isOvernightShift(s.clockInTime, s.clockOutTime);
            return (
              <tr key={`shift-${s.shiftId}`} className={s.status === 'ForceClosed' ? 'row--warning' : ''}>
                {showEmployee && <td>{s.employeeName ?? `#${s.employeeId}`}</td>}
                <td>
                  {new Intl.DateTimeFormat('en-CH', {
                    timeZone: 'Europe/Zurich',
                    dateStyle: 'medium',
                  }).format(new Date(s.clockInTime))}
                  {overnight && <span title="Overnight shift"> 🌙</span>}
                </td>
                <td>{formatZurichTime(s.clockInTime)}</td>
                <td>{s.clockOutTime ? formatZurichTime(s.clockOutTime) : '—'}</td>
                <td>{s.durationMinutes != null ? formatDuration(s.durationMinutes) : '—'}</td>
                <td>
                  <span className={`badge badge--${s.status === 'Closed' ? 'success' : s.status === 'ForceClosed' ? 'warning' : 'info'}`}>
                    {s.status}
                    {s.forcedCloseReason && (
                      <span title={s.forcedCloseReason}> ⚠</span>
                    )}
                  </span>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
