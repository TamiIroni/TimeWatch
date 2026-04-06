import { useState, useMemo } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { useShiftHistory } from '../hooks/useShifts';
import { useAbsenceHistory } from '../hooks/useAbsences';
import { ShiftHistoryTable, type HistoryRow } from '../components/shifts/ShiftHistoryTable';

export function ShiftHistoryPage() {
  const { logout } = useAuth();
  const [page, setPage] = useState(1);
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');

  const { data: shiftData, isLoading: shiftsLoading } = useShiftHistory({ page, from: from || undefined, to: to || undefined });
  const { data: absenceData, isLoading: absencesLoading } = useAbsenceHistory();

  const isLoading = shiftsLoading || absencesLoading;

  const rows = useMemo((): HistoryRow[] => {
    const shiftRows: HistoryRow[] = (shiftData?.items ?? []).map(s => ({ kind: 'shift', data: s }));

    // Filter absences to the same date range as the shift filter
    const absences = absenceData?.items ?? [];
    const fromDate = from ? new Date(from) : null;
    const toDate = to ? new Date(to) : null;

    const absenceRows: HistoryRow[] = absences
      .filter(a => {
        const d = new Date(a.date);
        if (fromDate && d < fromDate) return false;
        if (toDate && d > toDate) return false;
        return true;
      })
      .map(a => ({ kind: 'absence', data: a }));

    // Merge and sort newest first
    const all = [...shiftRows, ...absenceRows];
    all.sort((a, b) => {
      const dateA = a.kind === 'shift' ? new Date(a.data.clockInTime) : new Date(a.data.date);
      const dateB = b.kind === 'shift' ? new Date(b.data.clockInTime) : new Date(b.data.date);
      return dateB.getTime() - dateA.getTime();
    });
    return all;
  }, [shiftData, absenceData, from, to]);

  const totalPages = shiftData ? Math.ceil(shiftData.total / shiftData.pageSize) : 1;

  return (
    <div className="page">
      <header className="page-header">
        <div className="page-header__left">
          <Link to="/dashboard" className="btn btn--ghost btn--sm">← Back</Link>
          <h1>My History</h1>
        </div>
        <button className="btn btn--ghost btn--sm" onClick={logout}>Sign Out</button>
      </header>

      <main className="page-main">
        <div className="filters">
          <div className="form-group form-group--inline">
            <label>From</label>
            <input type="date" value={from} onChange={(e) => { setFrom(e.target.value); setPage(1); }} />
          </div>
          <div className="form-group form-group--inline">
            <label>To</label>
            <input type="date" value={to} onChange={(e) => { setTo(e.target.value); setPage(1); }} />
          </div>
          {(from || to) && (
            <button className="btn btn--ghost btn--sm" onClick={() => { setFrom(''); setTo(''); setPage(1); }}>
              Clear
            </button>
          )}
        </div>

        {isLoading ? (
          <div className="loading">Loading...</div>
        ) : (
          <>
            <ShiftHistoryTable rows={rows} />
            {totalPages > 1 && (
              <div className="pagination">
                <button
                  className="btn btn--sm btn--ghost"
                  disabled={page === 1}
                  onClick={() => setPage(p => p - 1)}
                >
                  Previous
                </button>
                <span>Page {page} of {totalPages}</span>
                <button
                  className="btn btn--sm btn--ghost"
                  disabled={page >= totalPages}
                  onClick={() => setPage(p => p + 1)}
                >
                  Next
                </button>
              </div>
            )}
          </>
        )}
      </main>
    </div>
  );
}
