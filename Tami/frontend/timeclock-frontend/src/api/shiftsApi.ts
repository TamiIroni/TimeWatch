import api from './axiosInstance';
import type { PagedResult, Shift, ShiftSummary } from '../types';

export async function clockIn(): Promise<Shift> {
  const res = await api.post('/api/shifts/clock-in');
  return res.data;
}

export async function clockOut(): Promise<Shift> {
  const res = await api.post('/api/shifts/clock-out');
  return res.data;
}

export async function getCurrentShift(): Promise<Shift | null> {
  const res = await api.get('/api/shifts/current');
  if (res.data?.status === 'NotClockedIn') return null;
  return res.data;
}

export async function getShiftHistory(params: {
  page?: number;
  pageSize?: number;
  from?: string;
  to?: string;
}): Promise<PagedResult<Shift>> {
  const res = await api.get('/api/shifts/history', { params });
  return res.data;
}

export async function getShiftSummary(period: 'week' | 'month'): Promise<ShiftSummary> {
  const res = await api.get('/api/shifts/summary', { params: { period } });
  return res.data;
}
