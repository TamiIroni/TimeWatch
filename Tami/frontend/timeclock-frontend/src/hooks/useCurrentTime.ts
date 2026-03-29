import { useQuery } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { getCurrentTime } from '../api/timeApi';

export function useCurrentTime() {
  const { data, error } = useQuery({
    queryKey: ['currentTime'],
    queryFn: getCurrentTime,
    refetchInterval: 5000,
    staleTime: 0,
  });

  // Local interpolation — advances every second between API polls
  const [displayTime, setDisplayTime] = useState<Date | null>(null);
  const lastFetchedAt = useRef<number>(Date.now());
  const lastServerTime = useRef<Date | null>(null);

  useEffect(() => {
    if (data?.zurichTime) {
      lastServerTime.current = new Date(data.zurichTime);
      lastFetchedAt.current = Date.now();
    }
  }, [data?.zurichTime]);

  useEffect(() => {
    const interval = setInterval(() => {
      if (lastServerTime.current) {
        const elapsed = Date.now() - lastFetchedAt.current;
        setDisplayTime(new Date(lastServerTime.current.getTime() + elapsed));
      }
    }, 1000);
    return () => clearInterval(interval);
  }, []);

  return { displayTime, dstActive: data?.dstActive, source: data?.source, error };
}
