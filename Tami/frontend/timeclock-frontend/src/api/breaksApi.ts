import api from './axiosInstance';
import type { Break } from '../types';

export async function startBreak(): Promise<Break> {
  const res = await api.post('/api/breaks/start');
  return res.data;
}

export async function endBreak(): Promise<Break> {
  const res = await api.post('/api/breaks/end');
  return res.data;
}

export async function getCurrentBreak(): Promise<Break | null> {
  const res = await api.get('/api/breaks/current');
  if (res.data?.status === 'NoActiveBreak') return null;
  return res.data;
}
