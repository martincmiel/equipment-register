import { defineConfig } from '@playwright/test'

// Not the app's own ports (5084, 5173), so the tests can run while the app does.
const apiUrl = 'http://localhost:5090'
const appPort = 5180

export default defineConfig({
  testDir: 'e2e',
  // On a fresh clone the first run took 27 s and over 30 s per test, while Vite prepared the app on
  // the first page load; the default 30 s failed it.
  timeout: 60_000,
  use: { baseURL: `http://localhost:${appPort}` },
  webServer: [
    {
      command: `node e2e/startApiOnTestDataCopy.mjs ${apiUrl}`,
      url: `${apiUrl}/api/categories`,
      // The first run also restores and builds the API.
      timeout: 180_000,
    },
    {
      // Without --bypass-lock, Vite refused to start while `npm run dev` ran for this project.
      command: `npx vite --port ${appPort} --strictPort --bypass-lock`,
      url: `http://localhost:${appPort}`,
      env: { API_URL: apiUrl },
    },
  ],
})
