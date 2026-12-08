import { useTranslation } from 'react-i18next';

import { useFormatters } from '../../i18n/useFormatters';

interface PaymentSummaryProps {
  merchantName: string;
  amount: `${number}`;
  currency: string;
}

export const PaymentSummary = ({ merchantName, amount, currency }: PaymentSummaryProps) => {
  const { t } = useTranslation();
  const { formatMoney } = useFormatters();

  return (
    <dl className="grid grid-cols-[auto_1fr] items-baseline gap-x-4 gap-y-2 rounded-lg bg-muted p-4">
      <dt className="text-sm text-muted-foreground">{t('checkout.merchant')}</dt>
      <dd className="text-right font-medium">{merchantName}</dd>
      <dt className="text-sm text-muted-foreground">{t('checkout.amount')}</dt>
      <dd className="text-right text-2xl font-semibold">{formatMoney(amount, currency)}</dd>
    </dl>
  );
};
