import { expect, test } from "@playwright/test";
import {
    fillNewProject,
    generateNewProject,
    password,
    pin,
    signUpAndLogInChild,
    uniqueEmail,
} from "./helpers";

/**
 * Proves the friendly "slow down" and "come back tomorrow" states in the browser.
 * The API answers are faked with page.route, so the real limits stay untouched
 * and no other spec can trip them.
 */

const slowDown = "Slow down a little and try again in a minute.";
const dailyLimit = "That's all the new projects for today. Come back tomorrow!";
const childName = "Zanele";

const tooManyRequests = {
    status: 429,
    headers: { "Retry-After": "60" },
    contentType: "application/problem+json",
    body: JSON.stringify({
        type: "https://tools.ietf.org/html/rfc6585#section-4",
        title: slowDown,
        status: 429,
        code: "too_many_requests",
    }),
};

function dailyLimitReply(code: string) {
    return {
        status: 429,
        contentType: "application/problem+json",
        body: JSON.stringify({
            title: dailyLimit,
            status: 429,
            code,
        }),
    };
}

test("sign-in and sign-up show a kind slow-down message, not an error", async ({
    page,
}) => {
    await page.route("**/api/auth/signin", (route) =>
        route.fulfill(tooManyRequests),
    );
    await page.route("**/api/auth/signup", (route) =>
        route.fulfill(tooManyRequests),
    );

    await page.goto("/signin");
    await page.getByLabel("Email").fill(uniqueEmail("s51"));
    await page.getByLabel("Password").fill(password);
    await page.getByRole("button", { name: "Sign in" }).click();
    await expect(page.getByText(slowDown)).toBeVisible();
    await expect(page.getByText(/Too many tries/)).toHaveCount(0);
    await expect(page).toHaveURL(/\/signin$/);

    await page.goto("/signup");
    await page.getByLabel("Your name").fill("Nomsa Dlamini");
    await page.getByLabel("Email").fill(uniqueEmail("s51"));
    await page.getByLabel("Password").fill(password);
    await page.getByLabel(/I am this child's parent or guardian/).check();
    await page.getByRole("button", { name: "Create account" }).click();
    await expect(page.getByText(slowDown)).toBeVisible();
    await expect(page).toHaveURL(/\/signup$/);
});

test("the PIN pad says slow down, and it is not the lockout text", async ({
    page,
}) => {
    await page.goto("/signup");
    await page.getByLabel("Your name").fill("Nomsa Dlamini");
    await page.getByLabel("Email").fill(uniqueEmail("s51"));
    await page.getByLabel("Password").fill(password);
    await page.getByLabel(/I am this child's parent or guardian/).check();
    await page.getByRole("button", { name: "Create account" }).click();
    await expect(page).toHaveURL(/\/parent$/);
    await page.getByLabel("First name or nickname").fill(childName);
    await page.getByLabel("Teal").check({ force: true });
    await page.getByText("9-10", { exact: true }).click();
    await page.getByLabel("PIN (4 digits)").fill(pin);
    await page.getByLabel("Type the PIN again").fill(pin);
    await page.getByRole("button", { name: "Add child" }).click();
    await expect(
        page.getByRole("list", { name: "Your children" }).getByText(childName),
    ).toBeVisible();

    await page.route("**/api/auth/child-session", (route) =>
        route.request().method() === "POST"
            ? route.fulfill(tooManyRequests)
            : route.continue(),
    );
    await page.getByRole("button", { name: "Let a child log in" }).click();
    await page.getByRole("button", { name: childName }).click();
    for (const digit of pin) {
        await page.getByRole("button", { name: digit, exact: true }).click();
    }
    await page.getByRole("button", { name: "Let’s go" }).click();
    await expect(page.getByRole("alert").getByText(slowDown)).toBeVisible();
    await expect(page.getByText(/Too many tries/)).toHaveCount(0);
});

test("a child sees kind messages when the limits say wait", async ({
    page,
}) => {
    test.setTimeout(90_000);
    await signUpAndLogInChild(page, uniqueEmail("s51"), childName);

    await test.step("new project: both daily limits say come back tomorrow", async () => {
        for (const code of [
            "daily_limit_reached",
            "family_daily_limit_reached",
        ]) {
            await page.route("**/api/quest-requests", (route) =>
                route.request().method() === "POST"
                    ? route.fulfill(dailyLimitReply(code))
                    : route.continue(),
            );
            await fillNewProject(page);
            await generateNewProject(page);
            await expect(page.getByText(dailyLimit)).toBeVisible();
            await expect(page).toHaveURL(/\/projects\/new$/);
            await page.unroute("**/api/quest-requests");
        }
    });

    await test.step("new project: too many requests says slow down", async () => {
        await page.route("**/api/quest-requests", (route) =>
            route.request().method() === "POST"
                ? route.fulfill(tooManyRequests)
                : route.continue(),
        );
        await fillNewProject(page);
        await generateNewProject(page);
        await expect(page.getByText(slowDown)).toBeVisible();
        await expect(page).toHaveURL(/\/projects\/new$/);
        await page.unroute("**/api/quest-requests");
    });

    await test.step("the portfolio PDF link shows a message, not raw JSON", async () => {
        await page.route("**/api/me/portfolio.pdf", (route) =>
            route.fulfill(tooManyRequests),
        );
        await page.goto("/portfolio");
        let downloaded = false;
        page.on("download", () => {
            downloaded = true;
        });
        await page
            .getByRole("link", { name: "Export portfolio (PDF)" })
            .click();
        await expect(page.getByRole("alert").getByText(slowDown)).toBeVisible();
        expect(downloaded).toBe(false);
        await expect(page).toHaveURL(/\/portfolio$/);
        await page.unroute("**/api/me/portfolio.pdf");
    });
});
