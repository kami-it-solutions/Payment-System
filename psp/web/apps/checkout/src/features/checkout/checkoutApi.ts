export type PaymentMethodCode = 'card' | 'ips_qr';

export type CheckoutState = 'Open' | 'Expired' | 'Used';

export interface CheckoutDetails {
  merchantDisplayName: string;
  amount: `${number}`;
  currency: string;
  state: CheckoutState;
  expiresAt: string;
  paymentMethods: string[];
}

interface StartPaymentResponse {
  redirectUrl: string;
}

interface Problem {
  code?: string;
}

const paymentMethodCodes: readonly string[] = ['card', 'ips_qr'] satisfies PaymentMethodCode[];

export const isPaymentMethodCode = (code: string): code is PaymentMethodCode =>
  paymentMethodCodes.includes(code);

export class ApiError extends Error {
  readonly status: number;
  readonly code: string | undefined;

  constructor(status: number, code: string | undefined) {
    super(`Request failed with status ${String(status)}`);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
  }
}

const readJson = async <T>(response: Response): Promise<T> => {
  if (!response.ok) {
    const problem = (await response.json().catch(() => undefined)) as Problem | undefined;
    throw new ApiError(response.status, problem?.code);
  }

  return (await response.json()) as T;
};

const getTransactionPath = (transactionId: string) =>
  `/api/checkout/transactions/${encodeURIComponent(transactionId)}`;

export const getMerchantReturnPath = (transactionId: string) =>
  `${getTransactionPath(transactionId)}/return`;

export const fetchCheckout = async (transactionId: string) =>
  readJson<CheckoutDetails>(await fetch(getTransactionPath(transactionId)));

export const startPayment = async (transactionId: string, method: PaymentMethodCode) =>
  readJson<StartPaymentResponse>(
    await fetch(`${getTransactionPath(transactionId)}/payments`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ method }),
    }),
  );
