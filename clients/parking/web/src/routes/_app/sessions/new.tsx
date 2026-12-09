import { createFileRoute } from '@tanstack/react-router';
import { useId, useState, type SubmitEvent } from 'react';
import { useTranslation } from 'react-i18next';

import { DurationStepper } from '@/components/sessions/DurationStepper';
import { LoadFailed } from '@/components/sessions/LoadFailed';
import { Button } from '@/components/ui/button';
import { NativeSelect } from '@/components/ui/native-select';
import {
  useCreateOrder,
  useVehicles,
  useZoneDurations,
  useZones,
} from '@/features/sessions/useNewSession';
import { hasErrorCode } from '@/lib/api';
import { useFormatters } from '@/i18n/useFormatters';

const refreshingErrors = ['PRICE_CHANGED', 'DURATION_NOT_ALLOWED', 'OUTSIDE_PAID_HOURS'];

const NewSessionPage = () => {
  const { t } = useTranslation();
  const { formatDuration, formatMoney, formatTime, formatWeekdayTime } = useFormatters();
  const id = useId();
  const zones = useZones();
  const vehicles = useVehicles();
  const [chosenZoneId, setChosenZoneId] = useState<string>();
  const [chosenVehicleId, setChosenVehicleId] = useState<string>();
  const [chosenMinutes, setChosenMinutes] = useState<number>();
  const [idempotencyKey, setIdempotencyKey] = useState(() => crypto.randomUUID());
  const zoneId = chosenZoneId ?? zones.data?.[0]?.id;
  const vehicleId = chosenVehicleId ?? vehicles.data?.[0]?.id;
  const durations = useZoneDurations(zoneId);
  const order = useCreateOrder();

  if (zones.isPending || vehicles.isPending) {
    return (
      <p role="status" className="py-10 text-center text-muted-foreground">
        {t('common.loading')}
      </p>
    );
  }

  if (zones.isError || vehicles.isError) {
    return (
      <LoadFailed
        onRetry={() => {
          void zones.refetch();
          void vehicles.refetch();
        }}
      />
    );
  }

  const zone = zones.data.find((item) => item.id === zoneId);
  const vehicle = vehicles.data.find((item) => item.id === vehicleId);
  const options = durations.data?.durations ?? [];
  const chosenIndex = options.findIndex((option) => option.minutes === chosenMinutes);
  const durationIndex = Math.max(chosenIndex, 0);
  const selected = options.at(durationIndex);
  const currency = durations.data?.currency ?? zone?.currency ?? '';
  const duration = selected ? formatDuration(selected.minutes) : '';
  const price = selected ? formatMoney(selected.price, currency) : '';
  const isRedirecting = order.isPending || order.isSuccess;

  const chooseAgain = () => {
    setIdempotencyKey(crypto.randomUUID());
    order.reset();
  };

  const changeDuration = (index: number) => {
    setChosenMinutes(options[index]?.minutes);
    chooseAgain();
  };

  const handleSubmit = (event: SubmitEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!selected || !zoneId || !vehicleId) {
      return;
    }

    order.mutate(
      {
        request: {
          zoneId,
          vehicleId,
          pricing: 'Hourly',
          durationMinutes: selected.minutes,
          amount: selected.price,
          currency,
        },
        idempotencyKey,
      },
      {
        onError: (error) => {
          if (refreshingErrors.some((code) => hasErrorCode(error, code))) {
            setIdempotencyKey(crypto.randomUUID());
            void durations.refetch();
          } else if (hasErrorCode(error, 'PAYMENT_PROVIDER_ERROR')) {
            setIdempotencyKey(crypto.randomUUID());
          }
        },
      },
    );
  };

  const getErrorMessage = () => {
    if (!order.isError) {
      return null;
    }
    if (hasErrorCode(order.error, 'PRICE_CHANGED')) {
      return t('newSession.errors.priceChanged');
    }
    if (refreshingErrors.some((code) => hasErrorCode(order.error, code))) {
      return t('newSession.errors.durationUnavailable');
    }
    if (hasErrorCode(order.error, 'PAYMENT_PROVIDER_UNAVAILABLE')) {
      return t('newSession.errors.paymentUnavailable');
    }
    if (hasErrorCode(order.error, 'ACTIVE_SESSION_EXISTS')) {
      return t('newSession.errors.activeSessionExists');
    }
    return t('newSession.errors.failed');
  };

  const getDurationHint = () => {
    if (options.length === 1) {
      return t('newSession.durationFixed', { duration });
    }
    if (options.length > 1 && durations.data) {
      return t('newSession.durationRange', {
        min: formatDuration(options[0].minutes),
        max: formatDuration(options[options.length - 1].minutes),
        step: formatDuration(durations.data.stepMinutes),
      });
    }
    return '';
  };

  const errorMessage = getErrorMessage();
  const durationHint = getDurationHint();

  const renderDurations = () => {
    if (durations.isPending) {
      return <p className="text-sm text-muted-foreground">{t('common.loading')}</p>;
    }

    if (durations.isError) {
      return <LoadFailed onRetry={() => void durations.refetch()} />;
    }

    if (!selected) {
      return (
        <p className="rounded-lg bg-highlight-soft p-4 text-sm text-highlight-text">
          {durations.data.freeUntil
            ? t('newSession.freeUntil', { time: formatWeekdayTime(durations.data.freeUntil) })
            : t('newSession.free')}
        </p>
      );
    }

    return (
      <>
        <DurationStepper
          value={duration}
          canDecrease={durationIndex > 0}
          canIncrease={durationIndex < options.length - 1}
          onDecrease={() => {
            changeDuration(durationIndex - 1);
          }}
          onIncrease={() => {
            changeDuration(durationIndex + 1);
          }}
        />
        <p id={`${id}-duration-hint`} className="text-sm text-muted-foreground">
          {durationHint}
        </p>
        {selected.endsAtPaidHoursEnd && (
          <p className="text-sm font-medium text-highlight-text">
            {t('newSession.endsAtPaidHoursEnd', { time: formatTime(selected.endsAt) })}
          </p>
        )}
      </>
    );
  };

  return (
    <form
      onSubmit={handleSubmit}
      className="grid gap-8 md:grid-cols-[1fr_22rem] md:items-start md:gap-12"
    >
      <div className="space-y-6">
        <div className="space-y-2">
          <label htmlFor={`${id}-zone`} className="text-sm font-medium">
            {t('newSession.zone')}
          </label>
          <NativeSelect
            id={`${id}-zone`}
            value={zoneId}
            onChange={(event) => {
              setChosenZoneId(event.target.value);
              setChosenMinutes(undefined);
              chooseAgain();
            }}
          >
            {zones.data.map((item) => (
              <option key={item.id} value={item.id}>
                {item.name}
              </option>
            ))}
          </NativeSelect>
        </div>
        <div className="space-y-2">
          <label htmlFor={`${id}-vehicle`} className="text-sm font-medium">
            {t('newSession.vehicle')}
          </label>
          <NativeSelect
            id={`${id}-vehicle`}
            value={vehicleId}
            onChange={(event) => {
              setChosenVehicleId(event.target.value);
              chooseAgain();
            }}
          >
            {vehicles.data.map((item) => (
              <option key={item.id} value={item.id}>
                {item.plate}
              </option>
            ))}
          </NativeSelect>
        </div>
        <fieldset className="space-y-2" aria-describedby={`${id}-duration-hint`}>
          <legend className="mb-2 text-sm font-medium">{t('newSession.duration')}</legend>
          {renderDurations()}
        </fieldset>
      </div>
      <section
        aria-labelledby={`${id}-summary`}
        className="space-y-4 md:rounded-lg md:border md:border-border md:p-6"
      >
        <h2 id={`${id}-summary`} className="sr-only md:not-sr-only md:text-lg md:font-semibold">
          {t('newSession.summary')}
        </h2>
        <dl className="hidden gap-x-4 gap-y-2 text-sm md:grid md:grid-cols-[auto_1fr]">
          <dt className="text-muted-foreground">{t('newSession.zone')}</dt>
          <dd className="text-right font-medium">{zone?.name}</dd>
          <dt className="text-muted-foreground">{t('newSession.vehicle')}</dt>
          <dd className="text-right font-medium">{vehicle?.plate}</dd>
          <dt className="text-muted-foreground">{t('newSession.duration')}</dt>
          <dd className="text-right font-medium">{duration}</dd>
        </dl>
        {selected && (
          <div className="rounded-lg bg-highlight-soft p-4">
            <div className="flex items-baseline justify-between">
              <span className="text-sm text-highlight-text">{t('newSession.price')}</span>
              <span className="text-2xl font-semibold text-highlight-text">{price}</span>
            </div>
            <p className="mt-2 text-sm text-muted-foreground">{t('newSession.priceNote')}</p>
          </div>
        )}
        {errorMessage && (
          <p role="alert" className="rounded-lg bg-danger-soft p-4 text-sm text-danger-text">
            {errorMessage}
          </p>
        )}
        <Button
          type="submit"
          size="lg"
          className="w-full"
          disabled={!selected || !vehicle || isRedirecting}
        >
          {isRedirecting ? t('newSession.redirecting') : t('newSession.pay', { amount: price })}
        </Button>
      </section>
    </form>
  );
};

export const Route = createFileRoute('/_app/sessions/new')({
  staticData: { titleKey: 'newSession.title', width: 'wide' },
  component: NewSessionPage,
});
