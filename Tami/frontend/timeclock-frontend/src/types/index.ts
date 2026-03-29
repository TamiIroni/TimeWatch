export interface Employee {
  employeeId: number;
  externalId: string;
  firstName: string;
  lastName: string;
  email: string;
  role: 'Employee' | 'Admin';
  requirePasswordChange: boolean;
}

export interface Shift {
  shiftId: number;
  employeeId: number;
  employeeName?: string;
  clockInTime: string;
  clockOutTime?: string;
  durationMinutes?: number;
  status: 'Open' | 'Closed' | 'ForceClosed';
  forcedCloseReason?: string;
}

export interface ZurichTime {
  zurichTime: string;
  timeZone: string;
  dstActive: boolean;
  source: string;
}

export interface PagedResult<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface ShiftSummary {
  period: string;
  totalMinutes: number;
  shiftsCount: number;
  averageMinutes: number;
}

export interface EmployeeStatus {
  employeeId: number;
  externalId: string;
  firstName: string;
  lastName: string;
  isClockedIn: boolean;
  clockedInSince?: string;
  openShiftId?: number;
}
