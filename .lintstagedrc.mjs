import path from 'node:path';

// dotnet format --include ignores absolute paths
const relativeToRoot = (files) =>
  files.map((file) => `"${path.relative(process.cwd(), file)}"`).join(' ');

export default {
  'clients/parking/web/**/*.{ts,tsx}': [
    'pnpm --dir clients/parking/web exec prettier --write',
    'pnpm --dir clients/parking/web exec eslint --fix',
  ],
  'clients/parking/web/**/*.{js,css,json,md}':
    'pnpm --dir clients/parking/web exec prettier --write',
  'psp/web/**/*.{ts,tsx}': [
    'pnpm --dir psp/web exec prettier --write',
    'pnpm --dir psp/web exec eslint --fix',
  ],
  'psp/web/**/*.{js,css,json,md}': 'pnpm --dir psp/web exec prettier --write',
  'providers/bank/web/Bank.PaymentPage/{styles,wwwroot,scripts}/**/*.{js,mjs,css}':
    'pnpm --dir providers/bank/web/Bank.PaymentPage exec prettier --write',
  'providers/bank/web/Bank.PaymentPage/*.json':
    'pnpm --dir providers/bank/web/Bank.PaymentPage exec prettier --write',
  '**/*.cs': (files) => `dotnet format PaymentSystem.slnx --include ${relativeToRoot(files)}`,
};
