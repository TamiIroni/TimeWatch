import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { clockIn, clockOut, getCurrentShift, getShiftHistory, getShiftSummary } from '../api/shiftsApi';

export function useCurrentShift() {
  return useQuery({
    queryKey: ['currentShift'],
    queryFn: getCurrentShift,
    refetchInterval: 30000,
  });
}

export function useClockIn() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: clockIn,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['currentShift'] });
      qc.invalidateQueries({ queryKey: ['shiftHistory'] });
      qc.invalidateQueries({ queryKey: ['shiftSummary'] });
    },
  });
}

export function useClockOut() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: clockOut,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['currentShift'] });
      qc.invalidateQueries({ queryKey: ['shiftHistory'] });
      qc.invalidateQueries({ queryKey: ['shiftSummary'] });
    },
  });
}

export function useShiftHistory(params: { page?: number; from?: string; to?: string }) {
  return useQuery({
    queryKey: ['shiftHistory', params],
    queryFn: () => getShiftHistory({ ...params, pageSize: 20 }),
  });
}

export function useShiftSummary(period: 'week' | 'month') {
  return useQuery({
    queryKey: ['shiftSummary', period],
    queryFn: () => getShiftSummary(period),
  });
}
