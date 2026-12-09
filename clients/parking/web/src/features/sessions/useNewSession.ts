import { useMutation, useQuery } from '@tanstack/react-query';

import {
  createOrder,
  fetchVehicles,
  fetchZoneDurations,
  fetchZones,
  type CreateOrderRequest,
} from './sessionsApi';

const durationsRefreshMs = 60_000;

export const useZones = () => useQuery({ queryKey: ['zones'], queryFn: fetchZones });

export const useVehicles = () => useQuery({ queryKey: ['vehicles'], queryFn: fetchVehicles });

// Prices depend on the time of day, so they are read again while the page stays open.
export const useZoneDurations = (zoneId: string | undefined) =>
  useQuery({
    queryKey: ['zones', zoneId, 'durations'],
    queryFn: () => fetchZoneDurations(zoneId ?? ''),
    enabled: Boolean(zoneId),
    refetchInterval: durationsRefreshMs,
    refetchOnWindowFocus: 'always',
  });

interface CreateOrderVariables {
  request: CreateOrderRequest;
  idempotencyKey: string;
}

export const useCreateOrder = () =>
  useMutation({
    mutationFn: ({ request, idempotencyKey }: CreateOrderVariables) =>
      createOrder(request, idempotencyKey),
    onSuccess: ({ checkoutUrl }) => {
      window.location.assign(checkoutUrl);
    },
  });
