import { RotateCwIcon } from 'lucide-react';
import { useTranslation } from 'react-i18next';

interface RetryButtonProps {
  onRetry: () => void;
}

export const RetryButton = ({ onRetry }: RetryButtonProps) => {
  const { t } = useTranslation();

  return (
    <button
      type="button"
      onClick={onRetry}
      className="inline-flex h-12 w-full items-center justify-center gap-2 rounded-md bg-primary px-6 font-medium text-primary-foreground transition-colors hover:bg-primary-strong"
    >
      <RotateCwIcon aria-hidden="true" className="size-5" />
      {t('checkout.retry')}
    </button>
  );
};
