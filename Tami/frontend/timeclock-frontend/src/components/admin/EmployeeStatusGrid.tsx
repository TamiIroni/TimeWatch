import { useState } from 'react';
import { useEmployeeStatus, useForceCloseShift } from '../../hooks/useAdmin';
import { elapsedMinutes, formatDuration, formatZurichTime } from '../../utils';
import { ForceCloseModal } from './ForceCloseModal';

export function EmployeeStatusGrid() {
  const { data: employees, isLoading } = useEmployeeStatus();
  const forceClose = useForceCloseShift();
  const [selected, setSelected] = useState<{ shiftId: number; name: string } | null>(null);

  if (isLoading) return <div className="loading">Loading employee status...</div>;

  return (
    <div className="status-grid">
      <div className="status-grid__header">
        <h2>Live Employee Status</h2>
        <span className="badge badge--info">Auto-refreshes every 30s</span>
      </div>

      <div className="status-grid__cards">
        {employees?.map((emp) => {
          const absenceClass = emp.todayAbsenceType === 'DayOff'
            ? 'status-card--day-off'
            : emp.todayAbsenceType === 'SickDay'
              ? 'status-card--sick'
              : emp.isClockedIn
                ? 'status-card--active'
                : 'status-card--idle';

          return (
            <div
              key={emp.employeeId}
              className={`status-card ${absenceClass}`}
            >
              <div className="status-card__name">
                {emp.firstName} {emp.lastName}
              </div>
              <div className="status-card__id">{emp.externalId}</div>

              {emp.todayAbsenceType ? (
                <div className="status-card__absence">
                  {emp.todayAbsenceType === 'DayOff' ? 'Day Off' : 'Sick Day'}
                </div>
              ) : emp.isClockedIn && emp.clockedInSince ? (
                <>
                  <div className="status-card__time">
                    In since: {formatZurichTime(emp.clockedInSince)}
                  </div>
                  <div className="status-card__elapsed">
                    {formatDuration(elapsedMinutes(emp.clockedInSince))} elapsed
                  </div>
                  {emp.openShiftId && (
                    <button
                      className="btn btn--sm btn--warning"
                      onClick={() =>
                        setSelected({
                          shiftId: emp.openShiftId!,
                          name: `${emp.firstName} ${emp.lastName}`,
                        })
                      }
                    >
                      Force Close
                    </button>
                  )}
                </>
              ) : (
                <div className="status-card__time status-card__time--idle">Not clocked in</div>
              )}
            </div>
          );
        })}
      </div>

      {selected && (
        <ForceCloseModal
          employeeName={selected.name}
          onConfirm={async (reason) => {
            await forceClose.mutateAsync({ shiftId: selected.shiftId, reason });
            setSelected(null);
          }}
          onCancel={() => setSelected(null)}
        />
      )}
    </div>
  );
}
