import { createFileRoute, Outlet, useMatches } from '@tanstack/react-router';
import { useTranslation } from 'react-i18next';

import { AppShell } from '@/components/layout/AppShell';

const AppLayout = () => {
  const { t } = useTranslation();
  const page = useMatches({ select: (matches) => matches.at(-1)?.staticData });

  return (
    <AppShell title={t(page?.titleKey ?? 'app.name')} width={page?.width}>
      <Outlet />
    </AppShell>
  );
};

export const Route = createFileRoute('/_app')({ component: AppLayout });
