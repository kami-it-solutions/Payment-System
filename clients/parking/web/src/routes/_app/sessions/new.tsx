import { createFileRoute } from '@tanstack/react-router';
import { useId, useState, type ChangeEvent, type SubmitEvent } from 'react';
import { useTranslation } from 'react-i18next';

import { DurationStepper } from '@/components/sessions/DurationStepper';
import { Button } from '@/components/ui/button';
import { NativeSelect } from '@/components/ui/native-select';
import {
  currency,
  defaultZoneId,
  sampleVehicles,
  sampleZones,
  type Zone,
} from '@/features/sessions/sampleData';
import { useFormatters } from '@/i18n/useFormatters';

const NewSessionPage = () => {
  const { t } = useTranslation();
  const { formatDuration, formatMoney } = useFormatters();
  const id = useId();
  const [zoneId, setZoneId] = useState<string>(defaultZoneId);
  const [vehicleId, setVehicleId] = useState(sampleVehicles[0].id);
  const [durationIndex, setDurationIndex] = useState(0);

  const zone: Zone = sampleZones.find((item) => item.id === zoneId) ?? sampleZones[0];
  const vehicle = sampleVehicles.find((item) => item.id === vehicleId) ?? sampleVehicles[0];
  const selected = zone.durations[durationIndex];
  const shortest = zone.durations[0];
  const longest = zone.durations[zone.durations.length - 1];
  const duration = formatDuration(selected.minutes);
  const price = formatMoney(selected.price, currency);

  const durationHint =
    shortest === longest
      ? t('newSession.durationFixed', { duration })
      : t('newSession.durationRange', {
          min: formatDuration(shortest.minutes),
          max: formatDuration(longest.minutes),
          step: formatDuration(zone.stepMinutes),
        });

  const handleZoneChange = (event: ChangeEvent<HTMLSelectElement>) => {
    setZoneId(event.target.value);
    setDurationIndex(0);
  };

  const handleSubmit = (event: SubmitEvent<HTMLFormElement>) => {
    event.preventDefault();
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
          <NativeSelect id={`${id}-zone`} value={zoneId} onChange={handleZoneChange}>
            {sampleZones.map((item) => (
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
              setVehicleId(event.target.value);
            }}
          >
            {sampleVehicles.map((item) => (
              <option key={item.id} value={item.id}>
                {item.plate}
              </option>
            ))}
          </NativeSelect>
        </div>
        <fieldset className="space-y-2" aria-describedby={`${id}-duration-hint`}>
          <legend className="mb-2 text-sm font-medium">{t('newSession.duration')}</legend>
          <DurationStepper
            value={duration}
            canDecrease={durationIndex > 0}
            canIncrease={durationIndex < zone.durations.length - 1}
            onDecrease={() => {
              setDurationIndex((index) => index - 1);
            }}
            onIncrease={() => {
              setDurationIndex((index) => index + 1);
            }}
          />
          <p id={`${id}-duration-hint`} className="text-sm text-muted-foreground">
            {durationHint}
          </p>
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
          <dd className="text-right font-medium">{zone.name}</dd>
          <dt className="text-muted-foreground">{t('newSession.vehicle')}</dt>
          <dd className="text-right font-medium">{vehicle.plate}</dd>
          <dt className="text-muted-foreground">{t('newSession.duration')}</dt>
          <dd className="text-right font-medium">{duration}</dd>
        </dl>
        <div className="rounded-lg bg-highlight-soft p-4">
          <div className="flex items-baseline justify-between">
            <span className="text-sm text-highlight-text">{t('newSession.price')}</span>
            <span className="text-2xl font-semibold text-highlight-text">{price}</span>
          </div>
          <p className="mt-2 text-sm text-muted-foreground">{t('newSession.priceNote')}</p>
        </div>
        <Button type="submit" size="lg" className="w-full">
          {t('newSession.pay', { amount: price })}
        </Button>
      </section>
    </form>
  );
};

export const Route = createFileRoute('/_app/sessions/new')({
  staticData: { titleKey: 'newSession.title', width: 'wide' },
  component: NewSessionPage,
});
