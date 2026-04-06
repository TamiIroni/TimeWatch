import api from './axiosInstance';
import type { Employee } from '../types';

export async function login(email: string, password: string): Promise<{ accessToken: string; employee: Employee }> {
  const res = await api.post('/api/auth/login', { email, password });
  return res.data;
}

export async function logout(): Promise<void> {
  await api.post('/api/auth/logout');
}

export async function forgotPassword(email: string): Promise<void> {
  await api.post('/api/auth/forgot-password', { email });
}

export async function resetPassword(email: string, code: string, newPassword: string): Promise<void> {
  await api.post('/api/auth/reset-password', { email, code, newPassword });
}
