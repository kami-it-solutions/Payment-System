import { useTranslation } from 'react-i18next';

import { CheckoutNotice } from './CheckoutNotice';
import { RetryButton } from './RetryButton';

interface MerchantNoticeProps {
  merchantName: string;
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

export const ExpiredNotice = ({ merchantName }: MerchantNoticeProps) => {
  const { t } = useTranslation();

  return (
    <CheckoutNotice
      title={t('checkout.expired.title')}
      description={t('checkout.expired.description', { merchant: merchantName })}
    />
  );
};

export const UsedNotice = ({ merchantName }: MerchantNoticeProps) => {
  const { t } = useTranslation();

  return (
    <CheckoutNotice
      title={t('checkout.used.title')}
      description={t('checkout.used.description', { merchant: merchantName })}
    />
  );
};
