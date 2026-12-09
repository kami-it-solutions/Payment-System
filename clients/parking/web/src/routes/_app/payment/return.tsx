import { createFileRoute, Link } from '@tanstack/react-router';
import { CircleCheckIcon, CircleXIcon, ClockIcon, type LucideIcon } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { buttonVariants } from '@/components/ui/button';
import { cn } from '@/lib/utils';

type ReturnState = 'success' | 'failed' | 'checking';

interface ReturnSearch {
  merchantOrderId?: string;
  status?: string;
}

const stateIcons: Record<ReturnState, { icon: LucideIcon; className: string }> = {
  success: { icon: CircleCheckIcon, className: 'bg-success-soft text-success' },
  failed: { icon: CircleXIcon, className: 'bg-danger-soft text-danger-text' },
  checking: { icon: ClockIcon, className: 'bg-info-soft text-info-text' },
};

// The status in the URL comes from the browser and only picks the message. Unit 12 reads the order from Parking.Api.
const toReturnState = (status: string | undefined): ReturnState => {
  switch (status) {
    case 'Succeeded':
      return 'success';
    case 'Failed':
    case 'Expired':
      return 'failed';
    default:
      return 'checking';
  }
};

const PaymentReturnPage = () => {
  const { t } = useTranslation();
  const { status } = Route.useSearch();
  const state = toReturnState(status);
  const { icon: Icon, className } = stateIcons[state];

  return (
    <>
      <div className="flex flex-col items-center text-center">
        <span className={cn('flex size-16 items-center justify-center rounded-full', className)}>
          <Icon aria-hidden="true" className="size-9" />
        </span>
        <h2 className="mt-4 text-2xl font-semibold">{t(`paymentReturn.${state}.heading`)}</h2>
        <p className="mt-1 text-muted-foreground">{t(`paymentReturn.${state}.body`)}</p>
      </div>
      {state === 'failed' && (
        <Link to="/sessions/new" className={cn(buttonVariants({ size: 'lg' }), 'mt-8 w-full')}>
          {t('paymentReturn.failed.retry')}
        </Link>
      )}
    </>
  );
};

export const Route = createFileRoute('/_app/payment/return')({
  staticData: { titleKey: 'paymentReturn.title' },
  validateSearch: (search: Record<string, unknown>): ReturnSearch => ({
    merchantOrderId:
      typeof search.merchantOrderId === 'string' ? search.merchantOrderId : undefined,
    status: typeof search.status === 'string' ? search.status : undefined,
  }),
  component: PaymentReturnPage,
});
