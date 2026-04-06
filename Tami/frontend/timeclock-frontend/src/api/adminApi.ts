import api from './axiosInstance';
import type { EmployeeStatus, Employee, PagedResult, Shift } from '../types';

export async function getEmployeeStatus(): Promise<EmployeeStatus[]> {
  const res = await api.get('/api/admin/employees/status');
  return res.data;
}

export async function getEmployees(params?: { page?: number; pageSize?: number }): Promise<PagedResult<Employee>> {
  const res = await api.get('/api/admin/employees', { params });
  return res.data;
}

export async function createEmployee(data: {
  firstName: string;
  lastName: string;
  email: string;
  temporaryPassword: string;
  role?: string;
}): Promise<Employee> {
  const res = await api.post('/api/admin/employees', data);
  return res.data;
}

export async function deleteEmployee(id: number): Promise<void> {
  await api.delete(`/api/admin/employees/${id}`);
}

export async function forceCloseShift(shiftId: number, reason: string): Promise<Shift> {
  const res = await api.post(`/api/admin/shifts/${shiftId}/force-close`, { reason });
  return res.data;
}

export async function getAllShifts(params?: {
  page?: number;
  pageSize?: number;
  from?: string;
  to?: string;
}): Promise<PagedResult<Shift>> {
  const res = await api.get('/api/admin/shifts', { params });
  return res.data;
}

export async function exportShiftsCsv(from?: string, to?: string): Promise<Blob> {
  const res = await api.get('/api/admin/reports/export', {
    params: { from, to },
    responseType: 'blob',
  });
  return res.data;
}
