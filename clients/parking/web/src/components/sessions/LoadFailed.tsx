import { RotateCwIcon } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Button } from '../ui/button';

interface LoadFailedProps {
  onRetry: () => void;
}

export const LoadFailed = ({ onRetry }: LoadFailedProps) => {
  const { t } = useTranslation();

  return (
    <div role="alert" className="space-y-4 rounded-lg bg-danger-soft p-4 text-danger-text">
      <p>{t('common.loadFailed')}</p>
      <Button variant="outline" onClick={onRetry}>
        <RotateCwIcon aria-hidden="true" />
        {t('common.retry')}
      </Button>
    </div>
  );
};
