import { createContext, useContext, useState, useCallback, type ReactNode } from 'react';
import type { Employee } from '../types';
import { login as apiLogin, logout as apiLogout } from '../api/authApi';

interface AuthContextValue {
  employee: Employee | null;
  login: (email: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
  isAdmin: boolean;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [employee, setEmployee] = useState<Employee | null>(() => {
    const stored = localStorage.getItem('employee');
    return stored ? JSON.parse(stored) : null;
  });

  const login = useCallback(async (email: string, password: string) => {
    const result = await apiLogin(email, password);
    localStorage.setItem('accessToken', result.accessToken);
    localStorage.setItem('employee', JSON.stringify(result.employee));
    setEmployee(result.employee);
  }, []);

  const logout = useCallback(async () => {
    try { await apiLogout(); } catch { /* ignore */ }
    localStorage.removeItem('accessToken');
    localStorage.removeItem('employee');
    setEmployee(null);
  }, []);

  return (
    <AuthContext.Provider value={{
      employee,
      login,
      logout,
      isAdmin: employee?.role === 'Admin',
    }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
