import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { LiveClock } from '../components/clock/LiveClock';
import { ClockWidget } from '../components/clock/ClockWidget';
import { useShiftSummary } from '../hooks/useShifts';
import { formatDuration } from '../utils';

export function EmployeeDashboard() {
  const { employee, logout } = useAuth();
  const [period, setPeriod] = useState<'week' | 'month'>('week');
  const { data: summary } = useShiftSummary(period);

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
          <ClockWidget />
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
          </section>
        )}
      </main>
    </div>
  );
}
