const { defineConfig } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
function installedBrowser() {
    if (process.env.E2E_BROWSER_PATH) return process.env.E2E_BROWSER_PATH;
    if (process.platform !== 'win32') return undefined;
    for (const root of [process.env.ProgramFiles, process.env['ProgramFiles(x86)']].filter(Boolean)) {
        for (const relative of ['Microsoft/Edge/Application/msedge.exe', 'Google/Chrome/Application/chrome.exe']) {
            const file = path.join(root, relative);
            if (fs.existsSync(file)) return file;
        }
        const edgeCore = path.join(root, 'Microsoft/EdgeCore');
        if (fs.existsSync(edgeCore)) {
            for (const version of fs.readdirSync(edgeCore).sort((a, b) => b.localeCompare(a, undefined, { numeric: true }))) {
                const file = path.join(edgeCore, version, 'msedge.exe');
                if (fs.existsSync(file)) return file;
            }
        }
    }
    return undefined;
}
const executablePath = installedBrowser();
module.exports = defineConfig({
    testDir: './tests-web', workers: 1, timeout: 60000,
    use: { baseURL: process.env.E2E_BASE_URL || 'http://127.0.0.1:5189', headless: true, screenshot: 'only-on-failure',
        ...(executablePath ? { launchOptions: { executablePath } } : {}) },
    reporter: [['list'], ['json', { outputFile: 'TestResults/frontend.json' }]],
    outputDir: 'TestResults/browser'
});
