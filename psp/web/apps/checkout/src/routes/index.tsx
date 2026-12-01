import { createFileRoute, redirect } from '@tanstack/react-router';

import { sampleTransactionId } from '@/features/checkout/sampleData';

export const Route = createFileRoute('/')({
  beforeLoad: () => {
    throw redirect({ to: '/pay/$transactionId', params: { transactionId: sampleTransactionId } });
  },
});
