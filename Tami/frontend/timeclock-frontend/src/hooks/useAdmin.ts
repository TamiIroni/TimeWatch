import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { createEmployee, deleteEmployee, forceCloseShift, getEmployeeStatus, getEmployees, getAllShifts } from '../api/adminApi';

export function useEmployeeStatus() {
  return useQuery({
    queryKey: ['employeeStatus'],
    queryFn: getEmployeeStatus,
    refetchInterval: 30000,
  });
}

export function useAdminEmployees(page = 1) {
  return useQuery({
    queryKey: ['adminEmployees', page],
    queryFn: () => getEmployees({ page, pageSize: 20 }),
  });
}

export function useCreateEmployee() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: createEmployee,
    onSuccess: () => qc.invalidateQueries({ queryKey: ['adminEmployees'] }),
  });
}

export function useDeleteEmployee() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: number) => deleteEmployee(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['adminEmployees'] }),
  });
}

export function useForceCloseShift() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ shiftId, reason }: { shiftId: number; reason: string }) =>
      forceCloseShift(shiftId, reason),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['employeeStatus'] });
      qc.invalidateQueries({ queryKey: ['adminShifts'] });
    },
  });
}

export function useAdminShifts(params: { page?: number; from?: string; to?: string }) {
  return useQuery({
    queryKey: ['adminShifts', params],
    queryFn: () => getAllShifts({ ...params, pageSize: 20 }),
  });
}
