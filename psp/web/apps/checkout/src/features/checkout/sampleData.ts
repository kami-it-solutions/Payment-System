export type PaymentMethod = 'card' | 'ipsQr';

export interface CheckoutSample {
  merchantName: string;
  amount: `${number}`;
  currency: string;
  methods: PaymentMethod[];
}

export const sampleTransactionId = 'demo';

export const sampleCheckout: CheckoutSample = {
  merchantName: 'NS Parking System',
  amount: '60.00',
  currency: 'RSD',
  methods: ['card', 'ipsQr'],
};
