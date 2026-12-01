import 'i18next';

import type srLatn from './locales/sr-Latn.json';

declare module 'i18next' {
  interface CustomTypeOptions {
    resources: { translation: typeof srLatn };
  }
}
