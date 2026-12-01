import { createFileRoute } from '@tanstack/react-router';
import { CircleCheckIcon } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Button } from '@/components/ui/button';
import { samplePaidSession } from '@/features/payments/sampleData';
import { useFormatters } from '@/i18n/useFormatters';

const PaymentReturnPage = () => {
  const { t } = useTranslation();
  const { formatMoney, formatTime } = useFormatters();
  const { zoneName, plate, endsAt, amount, currency } = samplePaidSession;

  const details = [
    { label: t('paymentReturn.zone'), value: zoneName },
    { label: t('paymentReturn.vehicle'), value: plate },
    { label: t('paymentReturn.validUntil'), value: formatTime(endsAt), highlight: true },
    { label: t('paymentReturn.paid'), value: formatMoney(amount, currency) },
  ];

  return (
    <>
      <div className="flex flex-col items-center text-center">
        <span className="flex size-16 items-center justify-center rounded-full bg-success-soft">
          <CircleCheckIcon aria-hidden="true" className="size-9 text-success" />
        </span>
        <h2 className="mt-4 text-2xl font-semibold">{t('paymentReturn.success.heading')}</h2>
        <p className="mt-1 text-muted-foreground">{t('paymentReturn.success.body')}</p>
      </div>
      <dl className="mt-8 divide-y divide-border rounded-lg border border-border">
        {details.map(({ label, value, highlight }) => (
          <div key={label} className="flex justify-between gap-4 px-4 py-3">
            <dt className="text-muted-foreground">{label}</dt>
            <dd className={highlight ? 'font-semibold text-highlight-text' : 'font-medium'}>
              {value}
            </dd>
          </div>
        ))}
      </dl>
      <Button size="lg" className="mt-8 w-full">
        {t('paymentReturn.activeSessions')}
      </Button>
    </>
  );
};

export const Route = createFileRoute('/_app/payment/return')({
  staticData: { titleKey: 'paymentReturn.title' },
  component: PaymentReturnPage,
});
