import { defineConfig } from "@playwright/test";

const webUrl = "http://localhost:3000";
const apiUrl = "http://localhost:5100";
const isCi = Boolean(process.env.CI);

/**
 * One smoke flow at phone width, in Chromium only.
 *
 * `webServer` starts the API and the built web app, and waits for each health
 * URL, so local runs and CI use the same wiring. Both must be built first:
 * `dotnet build backend/src/NextGenMinds.Api` and `npm run build`.
 * PostgreSQL has to be running (`docker compose up -d`).
 */
export default defineConfig({
    testDir: "./e2e",
    outputDir: "./test-results",
    reporter: isCi ? [["list"], ["html", { open: "never" }]] : "list",
    forbidOnly: isCi,
    retries: isCi ? 1 : 0,
    workers: 1,
    use: {
        baseURL: webUrl,
        trace: "on-first-retry",
        screenshot: "only-on-failure",
        viewport: { width: 390, height: 844 },
        launchOptions: {
            // Local runs can point at a Chromium that is already installed.
            executablePath: process.env.PW_CHROMIUM_PATH || undefined,
        },
    },
    projects: [{ name: "chromium-phone", use: { browserName: "chromium" } }],
    webServer: [
        {
            command:
                "dotnet run --no-build --project ../backend/src/NextGenMinds.Api",
            url: `${apiUrl}/health`,
            env: {
                ASPNETCORE_ENVIRONMENT: "Development",
                ASPNETCORE_URLS: apiUrl,
                // Quiet by default; a failing run still prints warnings and errors.
                Logging__LogLevel__Default: "Warning",
            },
            reuseExistingServer: !isCi,
            timeout: 120_000,
            stdout: "pipe",
            stderr: "pipe",
        },
        {
            command: "npm start",
            url: webUrl,
            reuseExistingServer: !isCi,
            timeout: 60_000,
            stdout: "pipe",
            stderr: "pipe",
        },
    ],
});
