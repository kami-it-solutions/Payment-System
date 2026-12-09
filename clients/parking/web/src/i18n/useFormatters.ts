import { useTranslation } from 'react-i18next';

export const useFormatters = () => {
  const { t, i18n } = useTranslation();
  const locale = i18n.language;

  return {
    formatMoney: (amount: `${number}`, currency: string) => {
      const decimals = amount.includes('.') ? amount.length - amount.indexOf('.') - 1 : 0;
      return new Intl.NumberFormat(locale, {
        style: 'currency',
        currency,
        minimumFractionDigits: decimals,
        maximumFractionDigits: decimals,
      }).format(amount);
    },
    formatTime: (isoDate: string) =>
      new Intl.DateTimeFormat(locale, {
        hour: '2-digit',
        minute: '2-digit',
        timeZone: 'Europe/Belgrade',
      }).format(new Date(isoDate)),
    formatWeekdayTime: (isoDate: string) =>
      new Intl.DateTimeFormat(locale, {
        weekday: 'long',
        hour: '2-digit',
        minute: '2-digit',
        timeZone: 'Europe/Belgrade',
      }).format(new Date(isoDate)),
    formatDuration: (minutes: number) => {
      const hours = Math.floor(minutes / 60);
      const rest = minutes % 60;
      const parts: string[] = [];
      if (hours) {
        parts.push(t('duration.hours', { count: hours }));
      }
      if (rest) {
        parts.push(t('duration.minutes', { count: rest }));
      }
      return parts.join(' ');
    },
  };
};
