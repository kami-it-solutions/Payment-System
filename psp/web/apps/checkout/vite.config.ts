import tailwindcss from '@tailwindcss/vite';
import { tanstackRouter } from '@tanstack/router-plugin/vite';
import react from '@vitejs/plugin-react';
import { fileURLToPath, URL } from 'node:url';
import { defineConfig } from 'vite';

// Aspire passes the Psp.Api address. Psp.Api sends no CORS headers, so the browser reaches it on this origin.
const pspApiUrl = process.env['services__psp-api__https__0'] ?? 'https://localhost:7200';

export default defineConfig({
  plugins: [tanstackRouter({ target: 'react', autoCodeSplitting: true }), react(), tailwindcss()],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: {
    proxy: { '/api': { target: pspApiUrl, changeOrigin: true } },
  },
});
