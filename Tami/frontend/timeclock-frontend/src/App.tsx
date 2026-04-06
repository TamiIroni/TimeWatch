import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from './auth/AuthContext';
import { ProtectedRoute } from './auth/ProtectedRoute';
import { LoginPage } from './pages/LoginPage';
import { EmployeeDashboard } from './pages/EmployeeDashboard';
import { ShiftHistoryPage } from './pages/ShiftHistoryPage';
import { AdminDashboard } from './pages/AdminDashboard';
import { AdminEmployeesPage } from './pages/AdminEmployeesPage';
import { AdminShiftsPage } from './pages/AdminShiftsPage';
import { ForgotPasswordPage } from './pages/ForgotPasswordPage';

function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/forgot-password" element={<ForgotPasswordPage />} />

          <Route path="/dashboard" element={
            <ProtectedRoute><EmployeeDashboard /></ProtectedRoute>
          } />
          <Route path="/history" element={
            <ProtectedRoute><ShiftHistoryPage /></ProtectedRoute>
          } />

          <Route path="/admin" element={
            <ProtectedRoute adminOnly><AdminDashboard /></ProtectedRoute>
          } />
          <Route path="/admin/employees" element={
            <ProtectedRoute adminOnly><AdminEmployeesPage /></ProtectedRoute>
          } />
          <Route path="/admin/shifts" element={
            <ProtectedRoute adminOnly><AdminShiftsPage /></ProtectedRoute>
          } />

          <Route path="/" element={<Navigate to="/login" replace />} />
          <Route path="*" element={<Navigate to="/login" replace />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  );
}

export default App;
