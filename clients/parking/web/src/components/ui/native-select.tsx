import { ChevronDownIcon } from 'lucide-react';
import type { ComponentProps } from 'react';

import { cn } from '../../lib/utils';

export const NativeSelect = ({ className, ...props }: ComponentProps<'select'>) => (
  <div className="relative">
    <select
      className={cn(
        'h-11 w-full appearance-none rounded-md border border-input bg-background pr-10 pl-3 text-base',
        className,
      )}
      {...props}
    />
    <ChevronDownIcon
      aria-hidden="true"
      className="pointer-events-none absolute top-1/2 right-3 size-4 -translate-y-1/2 text-muted-foreground"
    />
  </div>
);
