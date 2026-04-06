import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { getTodayAbsence, setDayOff, setSickDay, deleteTodayAbsence, getAbsenceHistory } from '../api/absencesApi';

export function useTodayAbsence() {
  return useQuery({
    queryKey: ['todayAbsence'],
    queryFn: getTodayAbsence,
  });
}

export function useSetDayOff() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: setDayOff,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['todayAbsence'] });
      qc.invalidateQueries({ queryKey: ['shiftSummary'] });
      qc.invalidateQueries({ queryKey: ['absenceHistory'] });
    },
  });
}

export function useSetSickDay() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: setSickDay,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['todayAbsence'] });
      qc.invalidateQueries({ queryKey: ['shiftSummary'] });
      qc.invalidateQueries({ queryKey: ['absenceHistory'] });
    },
  });
}

export function useDeleteTodayAbsence() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: deleteTodayAbsence,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['todayAbsence'] });
      qc.invalidateQueries({ queryKey: ['shiftSummary'] });
      qc.invalidateQueries({ queryKey: ['absenceHistory'] });
    },
  });
}

export function useAbsenceHistory() {
  return useQuery({
    queryKey: ['absenceHistory'],
    queryFn: () => getAbsenceHistory({ pageSize: 100 }),
  });
}
