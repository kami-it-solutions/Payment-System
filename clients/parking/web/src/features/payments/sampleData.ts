export interface PaidSession {
  zoneName: string;
  plate: string;
  endsAt: string;
  amount: `${number}`;
  currency: string;
}

export const samplePaidSession: PaidSession = {
  zoneName: 'Crvena zona',
  plate: 'NS 123-AB',
  endsAt: '2026-12-01T14:30:00Z',
  amount: '60.00',
  currency: 'RSD',
};
