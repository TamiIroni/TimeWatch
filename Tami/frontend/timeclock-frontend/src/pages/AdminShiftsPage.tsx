import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useAdminShifts } from '../hooks/useAdmin';
import { ShiftHistoryTable, type HistoryRow } from '../components/shifts/ShiftHistoryTable';
import { exportShiftsCsv } from '../api/adminApi';

export function AdminShiftsPage() {
  const [page, setPage] = useState(1);
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [exporting, setExporting] = useState(false);

  const { data, isLoading } = useAdminShifts({ page, from: from || undefined, to: to || undefined });
  const totalPages = data ? Math.ceil(data.total / data.pageSize) : 1;

  async function handleExport() {
    setExporting(true);
    try {
      const blob = await exportShiftsCsv(from || undefined, to || undefined);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `shifts_${new Date().toISOString().slice(0, 10)}.csv`;
      a.click();
      URL.revokeObjectURL(url);
    } finally {
      setExporting(false);
    }
  }

  return (
    <div className="page">
      <header className="page-header">
        <div className="page-header__left">
          <Link to="/admin" className="btn btn--ghost btn--sm">← Back</Link>
          <h1>All Shifts</h1>
        </div>
        <button className="btn btn--secondary btn--sm" onClick={handleExport} disabled={exporting}>
          {exporting ? 'Exporting...' : 'Export CSV'}
        </button>
      </header>

      <main className="page-main">
        <div className="filters">
          <div className="form-group form-group--inline">
            <label>From</label>
            <input type="date" value={from} onChange={e => { setFrom(e.target.value); setPage(1); }} />
          </div>
          <div className="form-group form-group--inline">
            <label>To</label>
            <input type="date" value={to} onChange={e => { setTo(e.target.value); setPage(1); }} />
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
            <ShiftHistoryTable rows={(data?.items ?? []).map(s => ({ kind: 'shift' as const, data: s }))} showEmployee />
            {totalPages > 1 && (
              <div className="pagination">
                <button className="btn btn--sm btn--ghost" disabled={page === 1} onClick={() => setPage(p => p - 1)}>
                  Previous
                </button>
                <span>Page {page} of {totalPages}</span>
                <button className="btn btn--sm btn--ghost" disabled={page >= totalPages} onClick={() => setPage(p => p + 1)}>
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
