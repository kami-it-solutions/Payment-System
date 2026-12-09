import { ArrowLeftIcon } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { getMerchantReturnPath } from '@/features/checkout/checkoutApi';

interface BackToMerchantLinkProps {
  merchantName: string;
  transactionId: string;
}

export const BackToMerchantLink = ({ merchantName, transactionId }: BackToMerchantLinkProps) => {
  const { t } = useTranslation();

  return (
    <a
      href={getMerchantReturnPath(transactionId)}
      className="inline-flex h-12 w-full items-center justify-center gap-2 rounded-md bg-primary px-6 font-medium text-primary-foreground transition-colors hover:bg-primary-strong"
    >
      <ArrowLeftIcon aria-hidden="true" className="size-5" />
      {t('checkout.backToMerchant', { merchant: merchantName })}
    </a>
  );
};
