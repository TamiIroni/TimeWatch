import { renderHook, waitFor } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { createElement } from 'react';
import { useCurrentTime } from '../../hooks/useCurrentTime';

// ── Mock timeApi ───────────────────────────────────────────────────────────────
vi.mock('../../api/timeApi', () => ({
  getCurrentTime: vi.fn(),
}));

import { getCurrentTime } from '../../api/timeApi';

const makeWrapper = () => {
  const qc = new QueryClient({
    defaultOptions: { queries: { retry: false, refetchInterval: false } },
  });
  return ({ children }: { children: React.ReactNode }) =>
    createElement(QueryClientProvider, { client: qc }, children);
};

describe('useCurrentTime', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  // ── Initial state ────────────────────────────────────────────────────────────

  it('starts with null displayTime and no metadata', () => {
    vi.mocked(getCurrentTime).mockReturnValue(new Promise(() => {})); // never resolves

    const { result } = renderHook(() => useCurrentTime(), { wrapper: makeWrapper() });

    expect(result.current.displayTime).toBeNull();
    expect(result.current.dstActive).toBeUndefined();
    expect(result.current.source).toBeUndefined();
  });

  // ── Successful fetch ─────────────────────────────────────────────────────────

  it('exposes dstActive and source from query response', async () => {
    vi.mocked(getCurrentTime).mockResolvedValue({
      zurichTime: '2024-06-15T14:30:00.000+02:00',
      timeZone:   'Europe/Zurich',
      dstActive:  true,
      source:     'timeapi.io',
    });

    const { result } = renderHook(() => useCurrentTime(), { wrapper: makeWrapper() });

    await waitFor(() => expect(result.current.source).toBe('timeapi.io'));
    expect(result.current.dstActive).toBe(true);
  });

  it('sets displayTime within 1.5 seconds of query resolving', async () => {
    vi.mocked(getCurrentTime).mockResolvedValue({
      zurichTime: '2024-06-15T14:30:00.000+02:00',
      timeZone:   'Europe/Zurich',
      dstActive:  true,
      source:     'timeapi.io',
    });

    const { result } = renderHook(() => useCurrentTime(), { wrapper: makeWrapper() });

    // The 1s setInterval will set displayTime; wait up to 2s
    await waitFor(
      () => expect(result.current.displayTime).not.toBeNull(),
      { timeout: 2000 }
    );

    const displayMs = result.current.displayTime!.getTime();
    const serverMs  = new Date('2024-06-15T14:30:00.000+02:00').getTime();
    // displayTime should be close to serverTime (within ±5s)
    expect(Math.abs(displayMs - serverMs)).toBeLessThan(5000);
  }, 5000);

  // ── Error state ──────────────────────────────────────────────────────────────

  it('exposes error when fetch fails and displayTime stays null', async () => {
    vi.mocked(getCurrentTime).mockRejectedValue(new Error('network error'));

    const { result } = renderHook(() => useCurrentTime(), { wrapper: makeWrapper() });

    await waitFor(() => expect(result.current.error).not.toBeNull());
    expect(result.current.displayTime).toBeNull();
  });
});
