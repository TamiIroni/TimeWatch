import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useAdminEmployees, useCreateEmployee, useDeleteEmployee } from '../hooks/useAdmin';

export function AdminEmployeesPage() {
  const [page, setPage] = useState(1);
  const { data, isLoading } = useAdminEmployees(page);
  const createEmployee = useCreateEmployee();
  const deleteEmployee = useDeleteEmployee();
  const [showForm, setShowForm] = useState(false);
  const [form, setForm] = useState({ firstName: '', lastName: '', email: '', temporaryPassword: '', role: 'Employee' });
  const [formError, setFormError] = useState('');
  const [confirmDeleteId, setConfirmDeleteId] = useState<number | null>(null);

  const totalPages = data ? Math.ceil(data.total / data.pageSize) : 1;

  async function handleCreate(e: React.FormEvent) {
    e.preventDefault();
    setFormError('');
    try {
      await createEmployee.mutateAsync(form);
      setShowForm(false);
      setForm({ firstName: '', lastName: '', email: '', temporaryPassword: '', role: 'Employee' });
    } catch (err: any) {
      setFormError(err.response?.data?.message ?? 'Failed to create employee.');
    }
  }

  async function handleDelete(id: number) {
    await deleteEmployee.mutateAsync(id);
    setConfirmDeleteId(null);
  }

  return (
    <div className="page">
      <header className="page-header">
        <div className="page-header__left">
          <Link to="/admin" className="btn btn--ghost btn--sm">← Back</Link>
          <h1>Manage Employees</h1>
        </div>
        <button className="btn btn--primary btn--sm" onClick={() => setShowForm(!showForm)}>
          {showForm ? 'Cancel' : '+ New Employee'}
        </button>
      </header>

      <main className="page-main">
        {showForm && (
          <form onSubmit={handleCreate} className="form-card">
            <h3>Add Employee</h3>
            <div className="form-row">
              <div className="form-group">
                <label>First Name</label>
                <input value={form.firstName} onChange={e => setForm({ ...form, firstName: e.target.value })} required />
              </div>
              <div className="form-group">
                <label>Last Name</label>
                <input value={form.lastName} onChange={e => setForm({ ...form, lastName: e.target.value })} required />
              </div>
            </div>
            <div className="form-group">
              <label>Email</label>
              <input type="email" value={form.email} onChange={e => setForm({ ...form, email: e.target.value })} required />
            </div>
            <div className="form-group">
              <label>Temporary Password</label>
              <input type="password" value={form.temporaryPassword} onChange={e => setForm({ ...form, temporaryPassword: e.target.value })} required />
            </div>
            <div className="form-group">
              <label>Role</label>
              <select value={form.role} onChange={e => setForm({ ...form, role: e.target.value })}>
                <option value="Employee">Employee</option>
                <option value="Admin">Admin</option>
              </select>
            </div>
            {formError && <p className="error-text">{formError}</p>}
            <button type="submit" className="btn btn--primary" disabled={createEmployee.isPending}>
              {createEmployee.isPending ? 'Creating...' : 'Create Employee'}
            </button>
          </form>
        )}

        {isLoading ? (
          <div className="loading">Loading...</div>
        ) : (
          <>
            <div className="table-wrapper">
              <table className="table">
                <thead>
                  <tr>
                    <th>ID</th>
                    <th>Name</th>
                    <th>Email</th>
                    <th>Role</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {data?.items.map((emp) => (
                    <tr key={emp.employeeId}>
                      <td><code>{emp.externalId}</code></td>
                      <td>{emp.firstName} {emp.lastName}</td>
                      <td>{emp.email}</td>
                      <td>
                        <span className={`badge badge--${emp.role === 'Admin' ? 'warning' : 'info'}`}>
                          {emp.role}
                        </span>
                      </td>
                      <td>
                        <button
                          className="btn btn--danger btn--sm"
                          onClick={() => setConfirmDeleteId(emp.employeeId)}
                        >
                          Remove
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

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

        {confirmDeleteId !== null && (() => {
          const emp = data?.items.find(e => e.employeeId === confirmDeleteId);
          return (
            <div className="modal-overlay">
              <div className="modal">
                <h3>Remove Employee</h3>
                <p>
                  Are you sure you want to remove <strong>{emp?.firstName} {emp?.lastName}</strong>?
                  They will no longer be able to log in and will be removed from the list.
                </p>
                <div className="modal__actions">
                  <button className="btn btn--ghost" onClick={() => setConfirmDeleteId(null)}>
                    Cancel
                  </button>
                  <button
                    className="btn btn--danger"
                    disabled={deleteEmployee.isPending}
                    onClick={() => handleDelete(confirmDeleteId)}
                  >
                    {deleteEmployee.isPending ? 'Removing...' : 'Remove'}
                  </button>
                </div>
              </div>
            </div>
          );
        })()}
      </main>
    </div>
  );
}
