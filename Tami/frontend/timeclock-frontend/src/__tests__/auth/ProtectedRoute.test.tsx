import { render, screen } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { ProtectedRoute } from '../../auth/ProtectedRoute';
import type { Employee } from '../../types';

// ── Mock AuthContext so we control employee/isAdmin ────────────────────────────
vi.mock('../../auth/AuthContext', () => ({
  useAuth: vi.fn(),
}));

import { useAuth } from '../../auth/AuthContext';

const employeeUser: Employee = {
  employeeId:            1,
  externalId:            'EXT00001',
  firstName:             'Bob',
  lastName:              'Tester',
  email:                 'bob@test.com',
  role:                  'Employee',
  requirePasswordChange: false,
};

const adminUser: Employee = { ...employeeUser, role: 'Admin' };

function renderRoute(element: React.ReactNode) {
  return render(
    <MemoryRouter initialEntries={['/protected']}>
      <Routes>
        <Route path="/protected" element={element} />
        <Route path="/login"     element={<div>Login Page</div>} />
        <Route path="/dashboard" element={<div>Dashboard Page</div>} />
      </Routes>
    </MemoryRouter>
  );
}

describe('ProtectedRoute', () => {
  beforeEach(() => vi.clearAllMocks());

  it('renders children when authenticated', () => {
    vi.mocked(useAuth).mockReturnValue({
      employee: employeeUser,
      isAdmin:  false,
      login:    vi.fn(),
      logout:   vi.fn(),
    });

    renderRoute(
      <ProtectedRoute>
        <div>Secret Content</div>
      </ProtectedRoute>
    );

    expect(screen.getByText('Secret Content')).toBeInTheDocument();
  });

  it('redirects to /login when not authenticated', () => {
    vi.mocked(useAuth).mockReturnValue({
      employee: null,
      isAdmin:  false,
      login:    vi.fn(),
      logout:   vi.fn(),
    });

    renderRoute(
      <ProtectedRoute>
        <div>Secret Content</div>
      </ProtectedRoute>
    );

    expect(screen.getByText('Login Page')).toBeInTheDocument();
    expect(screen.queryByText('Secret Content')).not.toBeInTheDocument();
  });

  it('redirects to /dashboard when adminOnly but user is not admin', () => {
    vi.mocked(useAuth).mockReturnValue({
      employee: employeeUser,
      isAdmin:  false,
      login:    vi.fn(),
      logout:   vi.fn(),
    });

    renderRoute(
      <ProtectedRoute adminOnly>
        <div>Admin Only Content</div>
      </ProtectedRoute>
    );

    expect(screen.getByText('Dashboard Page')).toBeInTheDocument();
    expect(screen.queryByText('Admin Only Content')).not.toBeInTheDocument();
  });

  it('renders children for adminOnly route when user is admin', () => {
    vi.mocked(useAuth).mockReturnValue({
      employee: adminUser,
      isAdmin:  true,
      login:    vi.fn(),
      logout:   vi.fn(),
    });

    renderRoute(
      <ProtectedRoute adminOnly>
        <div>Admin Only Content</div>
      </ProtectedRoute>
    );

    expect(screen.getByText('Admin Only Content')).toBeInTheDocument();
  });
});
