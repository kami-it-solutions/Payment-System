import type { ReactNode } from 'react';

interface CheckoutNoticeProps {
  title: string;
  description: string;
  action?: ReactNode;
}

export const CheckoutNotice = ({ title, description, action }: CheckoutNoticeProps) => (
  <div className="mx-auto max-w-md px-4 py-10 text-center">
    <h1 className="text-lg font-semibold">{title}</h1>
    <p className="mt-2 text-muted-foreground">{description}</p>
    {action && <div className="mt-6">{action}</div>}
  </div>
);
