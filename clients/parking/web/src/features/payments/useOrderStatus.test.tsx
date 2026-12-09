import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { act, renderHook } from '@testing-library/react';
import type { ReactNode } from 'react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { fetchOrderStatus, type OrderStatusDetails } from './orderStatusApi';
import { useOrderStatus } from './useOrderStatus';

vi.mock('./orderStatusApi', () => ({ fetchOrderStatus: vi.fn() }));

const mockedPendingOrder: OrderStatusDetails = {
  orderId: '8c1f6a52-6a3e-4c55-9a0e-2f4d1d8b7e10',
  status: 'Pending',
  zoneName: 'Ekstra zona',
  plate: 'NS 123-AB',
  amount: '60.00',
  currency: 'RSD',
  session: null,
};

const renderOrderStatus = () => {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
  );
  return renderHook(() => useOrderStatus('merchant-order-1'), { wrapper });
};

const advance = (ms: number) => act(() => vi.advanceTimersByTimeAsync(ms));

const fireWindowEvent = (type: string) =>
  act(async () => {
    window.dispatchEvent(new Event(type));
    await vi.advanceTimersByTimeAsync(0);
  });

const getFetchCount = () => vi.mocked(fetchOrderStatus).mock.calls.length;

describe('useOrderStatus', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.mocked(fetchOrderStatus).mockResolvedValue(mockedPendingOrder);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('polls every second for 10 s, every 2 s up to 30 s, then every 5 s up to 5 minutes', async () => {
    renderOrderStatus();

    await advance(0);
    expect(getFetchCount()).toBe(1);
    await advance(10_000);
    expect(getFetchCount()).toBe(11);
    await advance(20_000);
    expect(getFetchCount()).toBe(21);
    await advance(270_000);
    expect(getFetchCount()).toBe(75);
  });

  it('stops after 5 minutes, then checks once when the page is visible again or back online', async () => {
    const { result } = renderOrderStatus();
    await advance(5 * 60_000);
    const fetchCountAtLimit = getFetchCount();

    await advance(10 * 60_000);
    expect(result.current.pollingEnded).toBe(true);
    expect(getFetchCount()).toBe(fetchCountAtLimit);

    await fireWindowEvent('visibilitychange');
    expect(getFetchCount()).toBe(fetchCountAtLimit + 1);

    await fireWindowEvent('offline');
    await fireWindowEvent('online');
    expect(getFetchCount()).toBe(fetchCountAtLimit + 2);
  });

  it('stops as soon as the order is no longer pending', async () => {
    vi.mocked(fetchOrderStatus)
      .mockResolvedValueOnce(mockedPendingOrder)
      .mockResolvedValue({ ...mockedPendingOrder, status: 'Failed' });
    renderOrderStatus();

    await advance(60_000);
    expect(getFetchCount()).toBe(2);
  });
});
