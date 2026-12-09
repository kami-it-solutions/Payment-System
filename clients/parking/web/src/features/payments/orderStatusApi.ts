import { readJson } from '@/lib/api';

export type OrderStatus = 'Pending' | 'Paid' | 'Failed' | 'Error' | 'Expired' | 'RefundPending';

export interface OrderStatusDetails {
  orderId: string;
  status: OrderStatus;
  zoneName: string;
  plate: string;
  amount: `${number}`;
  currency: string;
  session: { startsAt: string; endsAt: string } | null;
}

export const fetchOrderStatus = async (merchantOrderId: string) =>
  readJson<OrderStatusDetails>(
    await fetch(`/api/orders/by-merchant-order-id/${encodeURIComponent(merchantOrderId)}`),
  );
