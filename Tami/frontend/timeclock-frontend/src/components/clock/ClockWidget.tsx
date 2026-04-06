import { useState } from 'react';
import { useClockIn, useClockOut, useCurrentShift } from '../../hooks/useShifts';
import { useCurrentBreak, useStartBreak, useEndBreak } from '../../hooks/useBreaks';
import { formatZurichTime } from '../../utils';
import { ShiftProgressRing } from './ShiftProgressRing';
import type { Absence } from '../../types';

type WidgetState = 'idle' | 'clocked-in' | 'on-break' | 'loading' | 'error';

interface Props {
  todayAbsence?: Absence | null;
}

export function ClockWidget({ todayAbsence }: Props) {
  const { data: currentShift, isLoading: shiftLoading } = useCurrentShift();
  const { data: currentBreak, isLoading: breakLoading } = useCurrentBreak();
  const clockIn = useClockIn();
  const clockOut = useClockOut();
  const startBreak = useStartBreak();
  const endBreak = useEndBreak();
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const isClockedIn = currentShift !== null && currentShift !== undefined;
  const isOnBreak = isClockedIn && currentBreak !== null && currentBreak !== undefined;

  const isLoading =
    shiftLoading || breakLoading ||
    clockIn.isPending || clockOut.isPending ||
    startBreak.isPending || endBreak.isPending;

  const state: WidgetState =
    isLoading ? 'loading'
    : errorMsg ? 'error'
    : isOnBreak ? 'on-break'
    : isClockedIn ? 'clocked-in'
    : 'idle';

  async function handleClockIn() {
    setErrorMsg(null);
    try {
      await clockIn.mutateAsync();
    } catch (err: any) {
      setErrorMsg(err.response?.data?.message ?? 'Failed to clock in.');
    }
  }

  async function handleClockOut() {
    setErrorMsg(null);
    try {
      await clockOut.mutateAsync();
    } catch (err: any) {
      setErrorMsg(err.response?.data?.message ?? 'Failed to clock out.');
    }
  }

  async function handleStartBreak() {
    setErrorMsg(null);
    try {
      await startBreak.mutateAsync();
    } catch (err: any) {
      setErrorMsg(err.response?.data?.message ?? 'Failed to start break.');
    }
  }

  async function handleEndBreak() {
    setErrorMsg(null);
    try {
      await endBreak.mutateAsync();
    } catch (err: any) {
      setErrorMsg(err.response?.data?.message ?? 'Failed to end break.');
    }
  }

  if (todayAbsence) {
    const label = todayAbsence.type === 'DayOff' ? '🏖 Day Off' : '🤒 Sick Day';
    return (
      <div className="clock-widget clock-widget--absent">
        <div className="clock-widget__status">
          <span className="status-dot status-dot--gray" />
          <span>{label}</span>
        </div>
        <p className="clock-widget__absent-msg">Clock in is not available today.</p>
      </div>
    );
  }

  return (
    <div className={`clock-widget clock-widget--${state}`}>
      {state === 'loading' && (
        <div className="clock-widget__loading">
          <div className="spinner" />
          <p>Please wait...</p>
        </div>
      )}

      {(state === 'idle' || state === 'clocked-in' || state === 'on-break') && (
        <>
          <div className="clock-widget__status">
            {isOnBreak ? (
              <>
                <span className="status-dot status-dot--amber" />
                <span>On break</span>
              </>
            ) : isClockedIn ? (
              <>
                <span className="status-dot status-dot--green" />
                <span>Currently clocked in</span>
              </>
            ) : (
              <>
                <span className="status-dot status-dot--gray" />
                <span>Not clocked in</span>
              </>
            )}
          </div>

          {isClockedIn && currentShift && (
            <>
              <ShiftProgressRing clockInTime={currentShift.clockInTime} />
              <p className="clock-widget__since">
                Since: {formatZurichTime(currentShift.clockInTime)}
              </p>
              {isOnBreak && currentBreak && (
                <p className="clock-widget__break-since">
                  Break since: {formatZurichTime(currentBreak.startTime)}
                </p>
              )}
            </>
          )}

          {isClockedIn && (
            <button
              className={`btn btn--sm ${isOnBreak ? 'btn--primary' : 'btn--secondary'} btn--full`}
              onClick={isOnBreak ? handleEndBreak : handleStartBreak}
            >
              {isOnBreak ? 'End Break' : 'Start Break'}
            </button>
          )}

          <button
            className={`btn btn--lg ${isClockedIn ? 'btn--danger' : 'btn--primary'}`}
            onClick={isClockedIn ? handleClockOut : handleClockIn}
          >
            {isClockedIn ? 'Clock Out' : 'Clock In'}
          </button>
        </>
      )}

      {state === 'error' && (
        <div className="clock-widget__error">
          <p>{errorMsg}</p>
          <button className="btn btn--secondary" onClick={() => setErrorMsg(null)}>
            Dismiss
          </button>
        </div>
      )}
    </div>
  );
}
