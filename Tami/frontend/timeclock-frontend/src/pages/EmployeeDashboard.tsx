import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { LiveClock } from '../components/clock/LiveClock';
import { ClockWidget } from '../components/clock/ClockWidget';
import { useShiftSummary, useCurrentShift } from '../hooks/useShifts';
import { useTodayAbsence, useSetDayOff, useSetSickDay, useDeleteTodayAbsence } from '../hooks/useAbsences';
import { formatDuration, formatZurichTimeShort } from '../utils';

export function EmployeeDashboard() {
  const { employee, logout } = useAuth();
  const [period, setPeriod] = useState<'week' | 'month'>('week');
  const { data: summary } = useShiftSummary(period);
  const { data: currentShift } = useCurrentShift();
  const { data: todayAbsence } = useTodayAbsence();
  const setDayOff = useSetDayOff();
  const setSickDay = useSetSickDay();
  const deleteAbsence = useDeleteTodayAbsence();

  function handleAbsenceToggle(type: 'DayOff' | 'SickDay') {
    if (todayAbsence?.type === type) {
      deleteAbsence.mutate();
    } else if (type === 'DayOff') {
      setDayOff.mutate();
    } else {
      setSickDay.mutate();
    }
  }

  const absencePending = setDayOff.isPending || setSickDay.isPending || deleteAbsence.isPending;

  return (
    <div className="page">
      <header className="page-header">
        <div className="page-header__left">
          <h1>⏱ TimeClock</h1>
        </div>
        <div className="page-header__right">
          <span className="greeting">
            {employee?.firstName} {employee?.lastName}
          </span>
          <Link to="/history" className="btn btn--secondary btn--sm">
            My History
          </Link>
          <button className="btn btn--ghost btn--sm" onClick={logout}>
            Sign Out
          </button>
        </div>
      </header>

      <main className="page-main">
        <section className="dashboard-clock">
          <LiveClock />
          <ClockWidget todayAbsence={todayAbsence} />
        </section>

        <section className="absence-section">
          <h2 className="absence-section__title">Today's Status</h2>
          <div className="absence-buttons">
            <button
              className={`btn btn--lg absence-btn ${todayAbsence?.type === 'DayOff' ? 'absence-btn--active-off' : 'btn--secondary'}`}
              onClick={() => handleAbsenceToggle('DayOff')}
              disabled={absencePending}
            >
              🏖 Day Off{todayAbsence?.type === 'DayOff' ? ' ✓' : ''}
            </button>
            <button
              className={`btn btn--lg absence-btn ${todayAbsence?.type === 'SickDay' ? 'absence-btn--active-sick' : 'btn--secondary'}`}
              onClick={() => handleAbsenceToggle('SickDay')}
              disabled={absencePending}
            >
              🤒 Sick Day{todayAbsence?.type === 'SickDay' ? ' ✓' : ''}
            </button>
          </div>
          {todayAbsence && (
            <p className="absence-hint">
              Click again to cancel your {todayAbsence.type === 'DayOff' ? 'day off' : 'sick day'}.
            </p>
          )}
        </section>

        {summary && (
          <section className="dashboard-summary">
            <div className="summary-header">
              <h2>My Summary</h2>
              <div className="period-toggle">
                <button
                  className={`btn btn--sm ${period === 'week' ? 'btn--primary' : 'btn--ghost'}`}
                  onClick={() => setPeriod('week')}
                >
                  Last 7 Days
                </button>
                <button
                  className={`btn btn--sm ${period === 'month' ? 'btn--primary' : 'btn--ghost'}`}
                  onClick={() => setPeriod('month')}
                >
                  Last 30 Days
                </button>
              </div>
            </div>

            <div className="summary-cards">
              <div className="summary-card">
                <div className="summary-card__value">{formatDuration(summary.totalMinutes)}</div>
                <div className="summary-card__label">Total Hours</div>
              </div>
              <div className="summary-card">
                <div className="summary-card__value">{summary.shiftsCount}</div>
                <div className="summary-card__label">Shifts</div>
              </div>
              <div className="summary-card">
                <div className="summary-card__value">
                  {summary.shiftsCount > 0 ? formatDuration(summary.averageMinutes) : '—'}
                </div>
                <div className="summary-card__label">Avg. Shift</div>
              </div>
            </div>

            <div className={`shift-status-banner ${currentShift ? 'shift-status-banner--in' : 'shift-status-banner--out'}`}>
              {currentShift
                ? <>Clocked in since <strong>{formatZurichTimeShort(currentShift.clockInTime)}</strong></>
                : <>Welcome, {employee?.firstName}! You haven't clocked in yet.</>
              }
            </div>
          </section>
        )}
      </main>
    </div>
  );
}
