import api from './axiosInstance';
import type { Absence, PagedResult } from '../types';

export async function getTodayAbsence(): Promise<Absence | null> {
  const res = await api.get('/api/absences/today');
  if (res.data?.status === 'NoAbsence') return null;
  return res.data;
}

export async function setDayOff(): Promise<Absence> {
  const res = await api.post('/api/absences/day-off');
  return res.data;
}

export async function setSickDay(): Promise<Absence> {
  const res = await api.post('/api/absences/sick-day');
  return res.data;
}

export async function deleteTodayAbsence(): Promise<void> {
  await api.delete('/api/absences/today');
}

export async function getAbsenceHistory(params: { page?: number; pageSize?: number }): Promise<PagedResult<Absence>> {
  const res = await api.get('/api/absences/history', {
    params: { page: params.page ?? 1, pageSize: params.pageSize ?? 100 },
  });
  return res.data;
}
