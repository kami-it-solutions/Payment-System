import { createFileRoute, Link } from '@tanstack/react-router';
import {
  CircleCheckIcon,
  CircleHelpIcon,
  CircleXIcon,
  ClockIcon,
  LoaderCircleIcon,
  RotateCcwIcon,
  type LucideIcon,
} from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { buttonVariants } from '@/components/ui/button';
import type { OrderStatusDetails } from '@/features/payments/orderStatusApi';
import { useOrderStatus } from '@/features/payments/useOrderStatus';
import { useFormatters } from '@/i18n/useFormatters';
import { hasErrorCode } from '@/lib/api';
import { cn } from '@/lib/utils';

type ReturnView =
  'pending' | 'paid' | 'failed' | 'error' | 'refundPending' | 'expired' | 'unknown' | 'notFound';

interface ReturnSearch {
  merchantOrderId?: string;
}

const viewIcons: Record<ReturnView, { icon: LucideIcon; className: string; spin?: boolean }> = {
  pending: { icon: LoaderCircleIcon, className: 'bg-info-soft text-info-text', spin: true },
  paid: { icon: CircleCheckIcon, className: 'bg-success-soft text-success' },
  failed: { icon: CircleXIcon, className: 'bg-danger-soft text-danger-text' },
  error: { icon: CircleXIcon, className: 'bg-danger-soft text-danger-text' },
  refundPending: { icon: RotateCcwIcon, className: 'bg-warning-soft text-warning-text' },
  expired: { icon: CircleXIcon, className: 'bg-danger-soft text-danger-text' },
  unknown: { icon: ClockIcon, className: 'bg-info-soft text-info-text' },
  notFound: { icon: CircleHelpIcon, className: 'bg-muted text-muted-foreground' },
};

const retryViews: ReturnView[] = ['failed', 'error', 'expired'];

const toView = (details: OrderStatusDetails | undefined, pollingEnded: boolean): ReturnView => {
  switch (details?.status) {
    case 'Paid':
      return 'paid';
    case 'Failed':
      return 'failed';
    case 'Error':
      return 'error';
    case 'Expired':
      return 'expired';
    case 'RefundPending':
      return 'refundPending';
    default:
      return pollingEnded ? 'unknown' : 'pending';
  }
};

interface ReturnOutcomeProps {
  view: ReturnView;
  details?: OrderStatusDetails;
}

const ReturnOutcome = ({ view, details }: ReturnOutcomeProps) => {
  const { t } = useTranslation();
  const { formatMoney, formatTime } = useFormatters();
  const { icon: Icon, className, spin } = viewIcons[view];

  return (
    <>
      <div aria-live="polite" className="flex flex-col items-center text-center">
        <span className={cn('flex size-16 items-center justify-center rounded-full', className)}>
          <Icon aria-hidden="true" className={cn('size-9', spin && 'animate-spin')} />
        </span>
        <h2 className="mt-4 text-2xl font-semibold">{t(`paymentReturn.${view}.heading`)}</h2>
        {view !== 'notFound' && (
          <p className="mt-1 text-muted-foreground">{t(`paymentReturn.${view}.body`)}</p>
        )}
      </div>
      {view === 'paid' && details?.session && (
        <dl className="mt-8 divide-y rounded-lg border">
          {[
            [t('paymentReturn.details.zone'), details.zoneName],
            [t('paymentReturn.details.vehicle'), details.plate],
            [t('paymentReturn.details.validUntil'), formatTime(details.session.endsAt)],
            [t('paymentReturn.details.paid'), formatMoney(details.amount, details.currency)],
          ].map(([term, value]) => (
            <div key={term} className="flex justify-between gap-4 px-4 py-3">
              <dt className="text-muted-foreground">{term}</dt>
              <dd className="font-medium">{value}</dd>
            </div>
          ))}
        </dl>
      )}
      {retryViews.includes(view) && (
        <Link to="/sessions/new" className={cn(buttonVariants({ size: 'lg' }), 'mt-8 w-full')}>
          {t('paymentReturn.retry')}
        </Link>
      )}
      {view === 'notFound' && (
        <Link to="/sessions/new" className={cn(buttonVariants({ size: 'lg' }), 'mt-8 w-full')}>
          {t('paymentReturn.newSession')}
        </Link>
      )}
    </>
  );
};

const OrderReturn = ({ merchantOrderId }: { merchantOrderId: string }) => {
  const { order, pollingEnded } = useOrderStatus(merchantOrderId);

  if (hasErrorCode(order.error, 'ORDER_NOT_FOUND')) {
    return <ReturnOutcome view="notFound" />;
  }

  return <ReturnOutcome view={toView(order.data, pollingEnded)} details={order.data} />;
};

// The status in the URL comes from the browser and is ignored. Only Parking.Api knows the outcome.
const PaymentReturnPage = () => {
  const { merchantOrderId } = Route.useSearch();

  return merchantOrderId ? (
    <OrderReturn merchantOrderId={merchantOrderId} />
  ) : (
    <ReturnOutcome view="notFound" />
  );
};

export const Route = createFileRoute('/_app/payment/return')({
  staticData: { titleKey: 'paymentReturn.title' },
  validateSearch: (search: Record<string, unknown>): ReturnSearch => ({
    merchantOrderId:
      typeof search.merchantOrderId === 'string' ? search.merchantOrderId : undefined,
  }),
  component: PaymentReturnPage,
});
