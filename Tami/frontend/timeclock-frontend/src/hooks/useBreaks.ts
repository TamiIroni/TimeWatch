import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { startBreak, endBreak, getCurrentBreak } from '../api/breaksApi';

export function useCurrentBreak() {
  return useQuery({
    queryKey: ['currentBreak'],
    queryFn: getCurrentBreak,
    refetchInterval: 15000,
  });
}

export function useStartBreak() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: startBreak,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['currentBreak'] });
      qc.invalidateQueries({ queryKey: ['currentShift'] });
    },
  });
}

export function useEndBreak() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: endBreak,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['currentBreak'] });
      qc.invalidateQueries({ queryKey: ['currentShift'] });
    },
  });
}
