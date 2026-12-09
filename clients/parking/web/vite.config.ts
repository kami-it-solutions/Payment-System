/// <reference types="vitest/config" />
import tailwindcss from '@tailwindcss/vite';
import { tanstackRouter } from '@tanstack/router-plugin/vite';
import react from '@vitejs/plugin-react';
import { fileURLToPath, URL } from 'node:url';
import { defineConfig } from 'vite';

// Aspire passes the Parking.Api address. The API sends no CORS headers, so the browser reaches it on this origin.
const parkingApiUrl = process.env['services__parking-api__https__0'] ?? 'https://localhost:7100';

export default defineConfig({
  plugins: [tanstackRouter({ target: 'react', autoCodeSplitting: true }), react(), tailwindcss()],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: {
    proxy: { '/api': { target: parkingApiUrl, changeOrigin: true } },
  },
  // Testing Library cleans up after each test and turns on act only when the test globals are on.
  test: { environment: 'jsdom', globals: true, clearMocks: true },
});
