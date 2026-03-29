import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { LiveClock } from '../components/clock/LiveClock';
import { EmployeeStatusGrid } from '../components/admin/EmployeeStatusGrid';

export function AdminDashboard() {
  const { employee, logout } = useAuth();

  return (
    <div className="page">
      <header className="page-header">
        <div className="page-header__left">
          <h1>⏱ TimeClock Admin</h1>
        </div>
        <div className="page-header__right">
          <span className="greeting">{employee?.firstName} (Admin)</span>
          <Link to="/admin/employees" className="btn btn--secondary btn--sm">
            Manage Employees
          </Link>
          <Link to="/admin/shifts" className="btn btn--secondary btn--sm">
            All Shifts
          </Link>
          <button className="btn btn--ghost btn--sm" onClick={logout}>Sign Out</button>
        </div>
      </header>

      <main className="page-main">
        <LiveClock />
        <EmployeeStatusGrid />
      </main>
    </div>
  );
}
