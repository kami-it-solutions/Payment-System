import { MinusIcon, PlusIcon } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Button } from '../ui/button';

interface DurationStepperProps {
  value: string;
  canDecrease: boolean;
  canIncrease: boolean;
  onDecrease: () => void;
  onIncrease: () => void;
}

export const DurationStepper = ({
  value,
  canDecrease,
  canIncrease,
  onDecrease,
  onIncrease,
}: DurationStepperProps) => {
  const { t } = useTranslation();

  return (
    <div className="grid grid-cols-[3rem_1fr_3rem] gap-3">
      <Button
        variant="outline"
        size="icon-lg"
        aria-label={t('newSession.shorter')}
        disabled={!canDecrease}
        onClick={onDecrease}
      >
        <MinusIcon />
      </Button>
      <output
        aria-live="polite"
        className="flex h-12 items-center justify-center rounded-md border border-border text-lg font-semibold text-highlight-text"
      >
        {value}
      </output>
      <Button
        variant="outline"
        size="icon-lg"
        aria-label={t('newSession.longer')}
        disabled={!canIncrease}
        onClick={onIncrease}
      >
        <PlusIcon />
      </Button>
    </div>
  );
};
