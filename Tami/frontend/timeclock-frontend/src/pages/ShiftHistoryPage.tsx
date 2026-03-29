import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { useShiftHistory } from '../hooks/useShifts';
import { ShiftHistoryTable } from '../components/shifts/ShiftHistoryTable';

export function ShiftHistoryPage() {
  const { logout } = useAuth();
  const [page, setPage] = useState(1);
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');

  const { data, isLoading } = useShiftHistory({ page, from: from || undefined, to: to || undefined });

  const totalPages = data ? Math.ceil(data.total / data.pageSize) : 1;

  return (
    <div className="page">
      <header className="page-header">
        <div className="page-header__left">
          <Link to="/dashboard" className="btn btn--ghost btn--sm">← Back</Link>
          <h1>My Shift History</h1>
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
            <ShiftHistoryTable shifts={data?.items ?? []} />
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
