import { useTranslation } from 'react-i18next';

import { BackToMerchantLink } from './BackToMerchantLink';
import { CheckoutNotice } from './CheckoutNotice';
import { RetryButton } from './RetryButton';

interface MerchantNoticeProps {
  merchantName: string;
  transactionId: string;
}

interface LoadFailedNoticeProps {
  onRetry: () => void;
}

export const NotFoundNotice = () => {
  const { t } = useTranslation();

  return (
    <CheckoutNotice
      title={t('checkout.notFound.title')}
      description={t('checkout.notFound.description')}
    />
  );
};

export const LoadFailedNotice = ({ onRetry }: LoadFailedNoticeProps) => {
  const { t } = useTranslation();

  return (
    <CheckoutNotice
      title={t('checkout.failed.title')}
      description={t('checkout.failed.description')}
      action={<RetryButton onRetry={onRetry} />}
    />
  );
};

export const ExpiredNotice = ({ merchantName, transactionId }: MerchantNoticeProps) => {
  const { t } = useTranslation();

  return (
    <CheckoutNotice
      title={t('checkout.expired.title')}
      description={t('checkout.expired.description', { merchant: merchantName })}
      action={<BackToMerchantLink merchantName={merchantName} transactionId={transactionId} />}
    />
  );
};

export const UsedNotice = ({ merchantName, transactionId }: MerchantNoticeProps) => {
  const { t } = useTranslation();

  return (
    <CheckoutNotice
      title={t('checkout.used.title')}
      description={t('checkout.used.description', { merchant: merchantName })}
      action={<BackToMerchantLink merchantName={merchantName} transactionId={transactionId} />}
    />
  );
};
