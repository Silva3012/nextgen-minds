import { expect, test } from "@playwright/test";
import {
    fillNewProject,
    password,
    signUpAndLogInChild,
    uniqueEmail,
} from "./helpers";

const offerText =
    "A project like this already exists. Try it or make a new one.";

test("a child can try an approved project from another family, or make a new one", async ({
    browser,
}) => {
    // Three families sign up in this one test.
    test.setTimeout(120_000);
    const emailA = uniqueEmail("s24a");
    const emailB = uniqueEmail("s24b");
    const emailC = uniqueEmail("s24c");
    let interest = "";
    const generate = (page: import("@playwright/test").Page) =>
        page.getByRole("button", { name: "Generate my project" });

    await test.step("family A makes a project, sends it, and the parent approves it", async () => {
        const context = await browser.newContext({
            viewport: { width: 390, height: 844 },
        });
        const page = await context.newPage();
        await signUpAndLogInChild(page, emailA, "Amara");
        interest = await fillNewProject(page, interest);
        await generate(page).click();
        // An older approved project can match too: ask for a fresh one.
        const makeNew = page.getByRole("button", { name: "Make a new one" });
        await expect(
            makeNew.or(page.getByRole("button", { name: "Send to my parent" })),
        ).toBeVisible({ timeout: 20_000 });
        if (await makeNew.isVisible()) await makeNew.click();
        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/, {
            timeout: 30_000,
        });
        await page.getByRole("button", { name: "Send to my parent" }).click();
        await expect(
            page.getByText("Sent! Your parent will check it."),
        ).toBeVisible();

        await page.goto("/parent/approvals");
        await page.getByLabel("Email").fill(emailA);
        await page.getByLabel("Password").fill(password);
        await page.getByRole("button", { name: "Open parent area" }).click();
        await expect(page).toHaveURL(/\/parent\/approvals$/);
        await page.getByRole("button", { name: "Approve" }).first().click();
        await expect(
            page.getByText("Approved. Amara can start soon."),
        ).toBeVisible();
        await context.close();
    });

    await test.step("family B sees the offer, tries it, and sends it to its own parent", async () => {
        const context = await browser.newContext({
            viewport: { width: 390, height: 844 },
        });
        const page = await context.newPage();
        await signUpAndLogInChild(page, emailB, "Bongani");
        await fillNewProject(page, interest);
        await generate(page).click();

        await expect(page.getByText(offerText)).toBeVisible({
            timeout: 20_000,
        });
        const tryIt = page.getByRole("button", { name: "Try it" });
        const makeNew = page.getByRole("button", { name: "Make a new one" });
        for (const button of [tryIt, makeNew]) {
            const box = await button.boundingBox();
            expect(box?.height ?? 0).toBeGreaterThanOrEqual(44);
        }
        await page.screenshot({ path: "/tmp/shots-s24/offer-390.png" });
        await page.setViewportSize({ width: 1280, height: 800 });
        await page.screenshot({ path: "/tmp/shots-s24/offer-1280.png" });
        await page.setViewportSize({ width: 390, height: 844 });

        await tryIt.click();
        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/, {
            timeout: 20_000,
        });
        await page.getByRole("button", { name: "Send to my parent" }).click();
        await expect(
            page.getByText("Sent! Your parent will check it."),
        ).toBeVisible();

        await page.goto("/parent/approvals");
        await page.getByLabel("Email").fill(emailB);
        await page.getByLabel("Password").fill(password);
        await page.getByRole("button", { name: "Open parent area" }).click();
        await expect(page).toHaveURL(/\/parent\/approvals$/);
        await expect(page.getByText("Bongani wants to start")).toBeVisible();
        await context.close();
    });

    await test.step("family C presses Make a new one and gets the normal flow", async () => {
        const context = await browser.newContext({
            viewport: { width: 390, height: 844 },
        });
        const page = await context.newPage();
        await signUpAndLogInChild(page, emailC, "Chidi");
        await fillNewProject(page, interest);
        await generate(page).click();
        await expect(page.getByText(offerText)).toBeVisible({
            timeout: 20_000,
        });
        await page.getByRole("button", { name: "Make a new one" }).click();
        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/, {
            timeout: 30_000,
        });
        await expect(
            page.getByRole("button", { name: "Send to my parent" }),
        ).toBeVisible();
        await context.close();
    });
});
