import { cn } from '@psp/ui/lib/utils';
import { createFileRoute } from '@tanstack/react-router';
import {
  ChevronRightIcon,
  CreditCardIcon,
  LoaderCircleIcon,
  QrCodeIcon,
  type LucideIcon,
} from 'lucide-react';
import { useTranslation } from 'react-i18next';

import {
  ExpiredNotice,
  LoadFailedNotice,
  NotFoundNotice,
  UsedNotice,
} from '@/components/checkout/CheckoutNotices';
import { PaymentSummary } from '@/components/checkout/PaymentSummary';
import { RetryButton } from '@/components/checkout/RetryButton';
import {
  ApiError,
  isPaymentMethodCode,
  type PaymentMethodCode,
} from '@/features/checkout/checkoutApi';
import { useCheckout, useStartPayment } from '@/features/checkout/useCheckout';

const methodIcons: Record<PaymentMethodCode, LucideIcon> = {
  card: CreditCardIcon,
  ips_qr: QrCodeIcon,
};

const CheckoutPage = () => {
  const { transactionId } = Route.useParams();
  const { t } = useTranslation();
  const checkout = useCheckout(transactionId);
  const payment = useStartPayment(transactionId);

  if (checkout.isPending) {
    return (
      <p role="status" className="px-4 py-10 text-center text-muted-foreground">
        {t('checkout.loading')}
      </p>
    );
  }

  if (checkout.isError) {
    return checkout.error instanceof ApiError && checkout.error.status === 404 ? (
      <NotFoundNotice />
    ) : (
      <LoadFailedNotice onRetry={() => void checkout.refetch()} />
    );
  }

  const { merchantDisplayName, amount, currency, state, paymentMethods } = checkout.data;

  if (state === 'Expired') {
    return <ExpiredNotice merchantName={merchantDisplayName} transactionId={transactionId} />;
  }

  if (state === 'Used') {
    return <UsedNotice merchantName={merchantDisplayName} transactionId={transactionId} />;
  }

  const chosenMethod = payment.isIdle ? null : payment.variables;
  const isRedirecting = payment.isPending || payment.isSuccess;
  const errorMessage =
    payment.isError && chosenMethod
      ? payment.error instanceof ApiError && payment.error.code === 'PROVIDER_UNAVAILABLE'
        ? t(`checkout.methods.${chosenMethod}.unavailable`)
        : t('checkout.failed.description')
      : null;

  return (
    <div className="mx-auto max-w-md px-4 py-6 md:py-10">
      <PaymentSummary merchantName={merchantDisplayName} amount={amount} currency={currency} />
      {errorMessage && (
        <p role="alert" className="mt-6 rounded-lg bg-danger-soft p-4 text-sm text-danger-text">
          {errorMessage}
        </p>
      )}
      <h1 className="mt-8 text-lg font-semibold">{t('checkout.chooseMethod')}</h1>
      <ul className="mt-3 space-y-3">
        {paymentMethods.filter(isPaymentMethodCode).map((method) => {
          const Icon = methodIcons[method];
          const isChosen = isRedirecting && chosenMethod === method;

          return (
            <li key={method}>
              <button
                type="button"
                disabled={isRedirecting}
                onClick={() => {
                  payment.mutate(method);
                }}
                className={cn(
                  'flex w-full items-center gap-4 rounded-lg border border-border bg-card p-4 text-left transition-colors enabled:hover:border-primary enabled:hover:bg-primary-soft disabled:cursor-not-allowed',
                  isChosen ? 'border-primary bg-primary-soft' : 'disabled:opacity-50',
                )}
              >
                <Icon aria-hidden="true" className="size-6 shrink-0 text-primary" />
                <span className="flex-1">
                  <span className="block font-medium">{t(`checkout.methods.${method}.name`)}</span>
                  <span className="block text-sm text-muted-foreground">
                    {t(`checkout.methods.${method}.description`)}
                  </span>
                </span>
                {isChosen ? (
                  <LoaderCircleIcon
                    aria-hidden="true"
                    className="size-5 animate-spin text-primary"
                  />
                ) : (
                  <ChevronRightIcon aria-hidden="true" className="size-5 text-muted-foreground" />
                )}
              </button>
            </li>
          );
        })}
      </ul>
      <p aria-live="polite" className="mt-4 text-center text-sm text-muted-foreground">
        {isRedirecting && t('checkout.redirecting')}
      </p>
      {errorMessage && chosenMethod && (
        <div className="mt-4">
          <RetryButton
            onRetry={() => {
              payment.mutate(chosenMethod);
            }}
          />
        </div>
      )}
    </div>
  );
};

export const Route = createFileRoute('/pay/$transactionId')({ component: CheckoutPage });
