import process from 'node:process';
import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
    testDir: './e2e',
    testMatch: '**/*.e2e.ts',
    timeout: 60_000,
    workers: 1,

    reporter: [
        ['list'],
        ['html', { open: 'never' }],
    ],

    use: {
        baseURL: 'http://localhost:5173',
        timezoneId: 'UTC',
        trace: 'retain-on-failure',
        screenshot: 'only-on-failure',
    },

    projects: [
        {
            name: 'chromium',
            use: devices['Desktop Chrome'],
        },
    ],

    webServer: [
        {
            command: 'dotnet run --project src/Bookings.Api --launch-profile http',
            cwd: '..',
            url: 'http://localhost:5128/health',
            timeout: 120_000,
            reuseExistingServer: !process.env.CI,
        },
        {
            command: 'npm run dev -- --strictPort',
            url: 'http://localhost:5173',
            timeout: 60_000,
            reuseExistingServer: !process.env.CI,
        },
    ],
});