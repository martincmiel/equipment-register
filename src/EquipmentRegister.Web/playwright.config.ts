import { defineConfig } from '@playwright/test'

// Not the app's own ports (5084, 5173), so the tests can run while the app does.
const apiUrl = 'http://localhost:5090'
const appPort = 5180

export default defineConfig({
  testDir: 'e2e',
  // The first run after a clone takes about 30 s per test while Vite prepares the app, so the
  // default 30 s is too short.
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
      // --bypass-lock: without it Vite won't start while `npm run dev` runs for this project.
      command: `npx vite --port ${appPort} --strictPort --bypass-lock`,
      url: `http://localhost:${appPort}`,
      env: { API_URL: apiUrl },
    },
  ],
})
