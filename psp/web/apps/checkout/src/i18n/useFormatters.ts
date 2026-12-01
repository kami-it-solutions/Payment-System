import { useTranslation } from 'react-i18next';

export const useFormatters = () => {
  const { i18n } = useTranslation();

  return {
    formatMoney: (amount: `${number}`, currency: string) => {
      const decimals = amount.includes('.') ? amount.length - amount.indexOf('.') - 1 : 0;
      return new Intl.NumberFormat(i18n.language, {
        style: 'currency',
        currency,
        minimumFractionDigits: decimals,
        maximumFractionDigits: decimals,
      }).format(amount);
    },
  };
};
