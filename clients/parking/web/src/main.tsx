import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createRouter, RouterProvider } from '@tanstack/react-router';
import type { ParseKeys } from 'i18next';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';

import type { ShellWidth } from './components/layout/AppShell';
import './i18n/setupI18n';
import { routeTree } from './routeTree.gen';
import './styles/index.css';

const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
const router = createRouter({ routeTree });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }

  interface StaticDataRouteOption {
    titleKey?: ParseKeys;
    width?: ShellWidth;
  }
}

const rootElement = document.getElementById('root');
if (!rootElement) {
  throw new Error('Root element not found');
}

createRoot(rootElement).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  </StrictMode>,
);
