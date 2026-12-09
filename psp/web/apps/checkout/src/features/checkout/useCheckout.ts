import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { ApiError, fetchCheckout, startPayment, type PaymentMethodCode } from './checkoutApi';

const getCheckoutQueryKey = (transactionId: string) => ['checkout', transactionId] as const;

export const useCheckout = (transactionId: string) =>
  useQuery({
    queryKey: getCheckoutQueryKey(transactionId),
    queryFn: () => fetchCheckout(transactionId),
  });

export const useStartPayment = (transactionId: string) => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (method: PaymentMethodCode) => startPayment(transactionId, method),
    onSuccess: ({ redirectUrl }) => {
      window.location.replace(redirectUrl);
    },
    onError: (error) => {
      // An expired or already used transaction is shown by its state, so read it again.
      if (error instanceof ApiError && error.status === 409) {
        void queryClient.invalidateQueries({ queryKey: getCheckoutQueryKey(transactionId) });
      }
    },
  });
};
