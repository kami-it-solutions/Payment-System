import { cn } from '@psp/ui/lib/utils';
import { createFileRoute } from '@tanstack/react-router';
import {
  ChevronRightIcon,
  CreditCardIcon,
  LoaderCircleIcon,
  QrCodeIcon,
  type LucideIcon,
} from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { sampleCheckout, type PaymentMethod } from '@/features/checkout/sampleData';
import { useFormatters } from '@/i18n/useFormatters';

const methodIcons: Record<PaymentMethod, LucideIcon> = {
  card: CreditCardIcon,
  ipsQr: QrCodeIcon,
};

const CheckoutPage = () => {
  const { t } = useTranslation();
  const { formatMoney } = useFormatters();
  const [chosenMethod, setChosenMethod] = useState<PaymentMethod | null>(null);
  const { merchantName, amount, currency, methods } = sampleCheckout;

  return (
    <div className="mx-auto max-w-md px-4 py-6 md:py-10">
      <dl className="grid grid-cols-[auto_1fr] items-baseline gap-x-4 gap-y-2 rounded-lg bg-muted p-4">
        <dt className="text-sm text-muted-foreground">{t('checkout.merchant')}</dt>
        <dd className="text-right font-medium">{merchantName}</dd>
        <dt className="text-sm text-muted-foreground">{t('checkout.amount')}</dt>
        <dd className="text-right text-2xl font-semibold">{formatMoney(amount, currency)}</dd>
      </dl>
      <h1 className="mt-8 text-lg font-semibold">{t('checkout.chooseMethod')}</h1>
      <ul className="mt-3 space-y-3">
        {methods.map((method) => {
          const Icon = methodIcons[method];
          const isChosen = chosenMethod === method;

          return (
            <li key={method}>
              <button
                type="button"
                disabled={chosenMethod !== null}
                onClick={() => {
                  setChosenMethod(method);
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
        {chosenMethod && t('checkout.redirecting')}
      </p>
    </div>
  );
};

export const Route = createFileRoute('/pay/$transactionId')({ component: CheckoutPage });
