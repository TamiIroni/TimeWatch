import type { Shift } from '../../types';
import { formatZurichTime, formatDuration, isOvernightShift } from '../../utils';

interface Props {
  shifts: Shift[];
  showEmployee?: boolean;
}

export function ShiftHistoryTable({ shifts, showEmployee = false }: Props) {
  if (shifts.length === 0) {
    return <p className="empty-state">No shifts found.</p>;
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
          {shifts.map((s) => {
            const overnight = isOvernightShift(s.clockInTime, s.clockOutTime);
            return (
              <tr key={s.shiftId} className={s.status === 'ForceClosed' ? 'row--warning' : ''}>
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
