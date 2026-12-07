import { copyFileSync, mkdirSync } from 'node:fs';

const source = 'node_modules/@fontsource-variable/inter';
const target = 'wwwroot/fonts';

mkdirSync(target, { recursive: true });
for (const file of ['inter-latin-wght-normal.woff2', 'inter-latin-ext-wght-normal.woff2']) {
  copyFileSync(`${source}/files/${file}`, `${target}/${file}`);
}
copyFileSync(`${source}/LICENSE`, `${target}/LICENSE`);
