import { useState } from 'react';
import { useClockIn, useClockOut, useCurrentShift } from '../../hooks/useShifts';
import { formatZurichTime } from '../../utils';
import { ShiftProgressRing } from './ShiftProgressRing';

type WidgetState = 'idle' | 'clocked-in' | 'loading' | 'error';

export function ClockWidget() {
  const { data: currentShift, isLoading: shiftLoading } = useCurrentShift();
  const clockIn = useClockIn();
  const clockOut = useClockOut();
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const isClockedIn = currentShift !== null && currentShift !== undefined;

  const state: WidgetState =
    shiftLoading || clockIn.isPending || clockOut.isPending ? 'loading'
    : errorMsg ? 'error'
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

  return (
    <div className={`clock-widget clock-widget--${state}`}>
      {state === 'loading' && (
        <div className="clock-widget__loading">
          <div className="spinner" />
          <p>Please wait...</p>
        </div>
      )}

      {(state === 'idle' || state === 'clocked-in') && (
        <>
          <div className="clock-widget__status">
            {isClockedIn ? (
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
            </>
          )}

          <button
            className={`btn btn--lg ${isClockedIn ? 'btn--danger' : 'btn--primary'}`}
            onClick={isClockedIn ? handleClockOut : handleClockIn}
            disabled={false}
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
