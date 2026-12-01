import { createRootRoute, Outlet } from '@tanstack/react-router';
import { useTranslation } from 'react-i18next';

const RootLayout = () => {
  const { t } = useTranslation();

  return (
    <div className="min-h-dvh">
      <header className="border-b border-border bg-background">
        <div className="mx-auto flex h-14 max-w-md items-center px-4">
          <span className="text-lg font-semibold text-primary">{t('app.name')}</span>
        </div>
      </header>
      <main>
        <Outlet />
      </main>
    </div>
  );
};

export const Route = createRootRoute({ component: RootLayout });
