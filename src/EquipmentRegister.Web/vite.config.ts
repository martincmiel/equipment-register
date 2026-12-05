import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  resolve: { tsconfigPaths: true },
  server: {
    // The E2E tests set API_URL: they start their own API on a copy of the test data
    // (playwright.config.ts).
    proxy: { '/api': process.env.API_URL ?? 'http://localhost:5084' },
  },
})
