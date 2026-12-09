import { readJson } from '@/lib/api';

export interface Zone {
  id: string;
  name: string;
  kind: 'Zone' | 'Location';
  currency: string;
}

export interface Vehicle {
  id: string;
  plate: string;
}

export interface DurationOption {
  minutes: number;
  price: `${number}`;
  endsAt: string;
  endsAtPaidHoursEnd: boolean;
  offerDayTicket: boolean;
}

export interface ZoneDurations {
  zoneId: string;
  currency: string;
  stepMinutes: number;
  durations: DurationOption[];
  dayTicket: { price: `${number}`; endsAt: string } | null;
  freeUntil: string | null;
}

export interface CreateOrderRequest {
  zoneId: string;
  vehicleId: string;
  pricing: 'Hourly' | 'DayTicket';
  durationMinutes: number;
  amount: `${number}`;
  currency: string;
}

interface CreateOrderResponse {
  orderId: string;
  checkoutUrl: string;
}

export const fetchZones = async () => readJson<Zone[]>(await fetch('/api/zones'));

export const fetchVehicles = async () => readJson<Vehicle[]>(await fetch('/api/vehicles'));

export const fetchZoneDurations = async (zoneId: string) =>
  readJson<ZoneDurations>(await fetch(`/api/zones/${encodeURIComponent(zoneId)}/durations`));

export const createOrder = async (request: CreateOrderRequest, idempotencyKey: string) =>
  readJson<CreateOrderResponse>(
    await fetch('/api/orders', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'Idempotency-Key': idempotencyKey },
      body: JSON.stringify(request),
    }),
  );
