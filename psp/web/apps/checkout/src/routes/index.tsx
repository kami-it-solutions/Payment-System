import { createFileRoute } from '@tanstack/react-router';
import { useTranslation } from 'react-i18next';

const CheckoutPage = () => {
  const { t } = useTranslation();

  return (
    <main className="mx-auto max-w-md p-6">
      <h1 className="text-2xl font-semibold text-primary">{t('app.name')}</h1>
      <p className="mt-2 text-muted-foreground">{t('checkout.intro')}</p>
    </main>
  );
};

export const Route = createFileRoute('/')({ component: CheckoutPage });
