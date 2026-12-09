import { useQuery } from '@tanstack/react-query';
import { useEffect, useState } from 'react';

import { hasErrorCode } from '@/lib/api';

import { fetchOrderStatus } from './orderStatusApi';

const pollingLimitMs = 5 * 60_000;

const pollingSteps = [
  { untilMs: 10_000, everyMs: 1_000 },
  { untilMs: 30_000, everyMs: 2_000 },
  { untilMs: pollingLimitMs, everyMs: 5_000 },
];

const pollDelayAfter = (elapsedMs: number) =>
  pollingSteps.find((step) => elapsedMs < step.untilMs)?.everyMs ?? false;

// Polls while the order is pending. After the limit, focus and reconnect still check once each.
export const useOrderStatus = (merchantOrderId: string) => {
  const [openedAt] = useState(() => Date.now());
  const [pollingEnded, setPollingEnded] = useState(false);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setPollingEnded(true);
    }, pollingLimitMs);
    return () => {
      window.clearTimeout(timer);
    };
  }, []);

  const order = useQuery({
    queryKey: ['orderStatus', merchantOrderId],
    queryFn: () => fetchOrderStatus(merchantOrderId),
    refetchInterval: (query) => {
      const { data, error } = query.state;
      if ((data && data.status !== 'Pending') || hasErrorCode(error, 'ORDER_NOT_FOUND')) {
        return false;
      }
      return pollDelayAfter(Date.now() - openedAt);
    },
  });

  return { order, pollingEnded };
};
