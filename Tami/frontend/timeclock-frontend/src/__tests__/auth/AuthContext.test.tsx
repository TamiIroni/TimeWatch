import { render, screen, act, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { AuthProvider, useAuth } from '../../auth/AuthContext';
import type { Employee } from '../../types';

// ── Mock the API module ────────────────────────────────────────────────────────
vi.mock('../../api/authApi', () => ({
  login:  vi.fn(),
  logout: vi.fn(),
}));

import * as authApi from '../../api/authApi';

// ── Helpers ───────────────────────────────────────────────────────────────────

const mockEmployee: Employee = {
  employeeId:           1,
  externalId:           'EXT00001',
  firstName:            'Alice',
  lastName:             'Smith',
  email:                'alice@test.com',
  role:                 'Employee',
  requirePasswordChange: false,
};

const adminEmployee: Employee = {
  ...mockEmployee,
  employeeId: 2,
  email:      'admin@test.com',
  role:       'Admin',
};

function TestConsumer() {
  const { employee, login, logout, isAdmin } = useAuth();
  return (
    <div>
      <span data-testid="email">{employee?.email ?? 'none'}</span>
      <span data-testid="isAdmin">{String(isAdmin)}</span>
      <button onClick={() => login('alice@test.com', 'pass')}>Login</button>
      <button onClick={() => logout()}>Logout</button>
    </div>
  );
}

function renderWithProvider() {
  return render(
    <AuthProvider>
      <TestConsumer />
    </AuthProvider>
  );
}

// ── Tests ─────────────────────────────────────────────────────────────────────

describe('AuthContext', () => {
  beforeEach(() => {
    localStorage.clear();
    vi.clearAllMocks();
  });

  it('starts unauthenticated when localStorage is empty', () => {
    renderWithProvider();
    expect(screen.getByTestId('email').textContent).toBe('none');
  });

  it('hydrates from localStorage on mount', () => {
    localStorage.setItem('employee', JSON.stringify(mockEmployee));
    localStorage.setItem('accessToken', 'tok');
    renderWithProvider();
    expect(screen.getByTestId('email').textContent).toBe('alice@test.com');
  });

  it('login stores token and employee, updates state', async () => {
    vi.mocked(authApi.login).mockResolvedValue({
      accessToken: 'new-access-tok',
      employee:    mockEmployee,
    });

    renderWithProvider();
    await userEvent.click(screen.getByText('Login'));

    await waitFor(() =>
      expect(screen.getByTestId('email').textContent).toBe('alice@test.com')
    );
    expect(localStorage.getItem('accessToken')).toBe('new-access-tok');
    expect(JSON.parse(localStorage.getItem('employee')!).email).toBe('alice@test.com');
  });

  it('logout clears state and localStorage even if API throws', async () => {
    vi.mocked(authApi.logout).mockRejectedValue(new Error('network'));
    localStorage.setItem('employee', JSON.stringify(mockEmployee));
    localStorage.setItem('accessToken', 'tok');

    renderWithProvider();

    await userEvent.click(screen.getByText('Logout'));

    await waitFor(() =>
      expect(screen.getByTestId('email').textContent).toBe('none')
    );
    expect(localStorage.getItem('accessToken')).toBeNull();
    expect(localStorage.getItem('employee')).toBeNull();
  });

  it('isAdmin is true when role is Admin', async () => {
    vi.mocked(authApi.login).mockResolvedValue({
      accessToken: 'tok',
      employee:    adminEmployee,
    });

    renderWithProvider();
    await userEvent.click(screen.getByText('Login'));

    await waitFor(() =>
      expect(screen.getByTestId('isAdmin').textContent).toBe('true')
    );
  });

  it('isAdmin is false for Employee role', () => {
    localStorage.setItem('employee', JSON.stringify(mockEmployee));
    renderWithProvider();
    expect(screen.getByTestId('isAdmin').textContent).toBe('false');
  });

  it('useAuth throws when used outside AuthProvider', () => {
    const spy = vi.spyOn(console, 'error').mockImplementation(() => {});
    expect(() => render(<TestConsumer />)).toThrow();
    spy.mockRestore();
  });
});
