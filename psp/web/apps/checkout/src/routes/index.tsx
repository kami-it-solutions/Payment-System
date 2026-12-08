import { createFileRoute } from '@tanstack/react-router';

import { NotFoundNotice } from '@/components/checkout/CheckoutNotices';

export const Route = createFileRoute('/')({ component: NotFoundNotice });
