const { defineConfig } = require('@playwright/test');
module.exports = defineConfig({
    testDir: './tests-web', workers: 1, timeout: 60000,
    use: { baseURL: process.env.E2E_BASE_URL || 'http://127.0.0.1:5189', headless: true, screenshot: 'only-on-failure' },
    reporter: [['list'], ['json', { outputFile: 'TestResults/frontend.json' }]],
    outputDir: 'TestResults/browser'
});
