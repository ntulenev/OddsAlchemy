import { defineConfig } from '@playwright/test';

const baseURL = 'http://127.0.0.1:5187';
export default defineConfig({
  testDir: './e2e',
  use: { baseURL },
  workers: 1,
  webServer: {
    command: process.env.DEMO_COMMAND || 'dotnet run --no-build --no-launch-profile --project ../src/OddsAlchemy --urls ' + baseURL,
    url: baseURL + '/health',
    timeout: 30000
  }
});
