import { Link } from '@tanstack/react-router';
import {
  CarIcon,
  CircleParkingIcon,
  HistoryIcon,
  MapPinIcon,
  MenuIcon,
  TimerIcon,
  type LucideIcon,
} from 'lucide-react';
import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';

import { cn } from '../../lib/utils';
import { Button } from '../ui/button';

type NavKey = 'zones' | 'vehicles' | 'park' | 'active' | 'history';

interface NavItem {
  key: NavKey;
  icon: LucideIcon;
  to?: '/sessions/new';
}

const navItems: NavItem[] = [
  { key: 'zones', icon: MapPinIcon },
  { key: 'vehicles', icon: CarIcon },
  { key: 'park', icon: CircleParkingIcon, to: '/sessions/new' },
  { key: 'active', icon: TimerIcon },
  { key: 'history', icon: HistoryIcon },
];

interface NavListProps {
  placement: 'top' | 'bottom';
}

const NavList = ({ placement }: NavListProps) => {
  const { t } = useTranslation();
  const itemClass = cn(
    'flex items-center text-muted-foreground',
    placement === 'bottom' ? 'h-16 flex-col justify-center gap-1 text-xs' : 'h-10 px-3 text-sm',
  );

  return (
    <ul className={placement === 'bottom' ? 'grid grid-cols-5' : 'flex gap-1'}>
      {navItems.map(({ key, icon: Icon, to }) => {
        const content = (
          <>
            {placement === 'bottom' && <Icon aria-hidden="true" className="size-5" />}
            <span>{t(`nav.${key}`)}</span>
          </>
        );

        return (
          <li key={key}>
            {to ? (
              <Link
                to={to}
                className={cn(
                  itemClass,
                  'font-medium hover:text-foreground data-[status=active]:font-semibold data-[status=active]:text-primary',
                )}
              >
                {content}
              </Link>
            ) : (
              <span className={cn(itemClass, 'opacity-60')}>{content}</span>
            )}
          </li>
        );
      })}
    </ul>
  );
};

export type ShellWidth = 'narrow' | 'wide';

const widths: Record<ShellWidth, string> = { narrow: 'max-w-md', wide: 'max-w-4xl' };

interface AppShellProps {
  title: string;
  width?: ShellWidth;
  children: ReactNode;
}

export const AppShell = ({ title, width = 'narrow', children }: AppShellProps) => {
  const { t } = useTranslation();

  return (
    <div className="flex min-h-dvh flex-col">
      <header className="sticky top-0 z-10 border-b border-border bg-background">
        <div className="mx-auto flex h-14 max-w-5xl items-center gap-2 px-4">
          <Button
            variant="ghost"
            size="icon"
            aria-label={t('nav.menu')}
            className="-ml-2 md:hidden"
          >
            <MenuIcon />
          </Button>
          <h1 className="text-lg font-semibold md:hidden">{title}</h1>
          <span className="hidden text-lg font-semibold text-primary md:block">
            {t('app.name')}
          </span>
          <nav aria-label={t('nav.main')} className="ml-8 hidden md:block">
            <NavList placement="top" />
          </nav>
          <Button variant="ghost" className="ml-auto hidden md:inline-flex">
            {t('nav.signOut')}
          </Button>
        </div>
      </header>
      <main className="flex-1 pb-16 md:pb-0">
        <div className={cn('mx-auto px-4 py-6 md:py-10', widths[width])}>
          <h1 className="mb-8 hidden text-3xl font-semibold md:block">{title}</h1>
          {children}
        </div>
      </main>
      <nav
        aria-label={t('nav.main')}
        className="fixed inset-x-0 bottom-0 border-t border-border bg-background md:hidden"
      >
        <NavList placement="bottom" />
      </nav>
    </div>
  );
};
