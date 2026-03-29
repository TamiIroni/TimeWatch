import api from './axiosInstance';
import type { ZurichTime } from '../types';

export async function getCurrentTime(): Promise<ZurichTime> {
  const res = await api.get('/api/time/current');
  return res.data;
}
