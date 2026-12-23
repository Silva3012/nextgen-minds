import { expect, test } from "@playwright/test";
import { password, uniqueEmail } from "./helpers";

// Regression: after signing out and back in on the same tab, the router reused a page it had fetched
// while signed out ("go to sign in") and the app bounced between /parent and /signin for ever.
test("signing out and back in on the same tab lands on the parent area and stays there", async ({
    page,
}) => {
    const email = uniqueEmail("signin-loop");
    await page.goto("/signup");
    await page.getByLabel("Your name").fill("Nomsa Dlamini");
    await page.getByLabel("Email").fill(email);
    await page.getByLabel("Password").fill(password);
    await page.getByLabel(/I am this child's parent or guardian/).check();
    await page.getByRole("button", { name: "Create account" }).click();
    await expect(
        page.getByRole("heading", { name: "Welcome, Nomsa Dlamini" }),
    ).toBeVisible();

    await page.getByRole("button", { name: "Sign out" }).click();
    await expect(
        page.getByRole("heading", { name: "Parent sign in" }),
    ).toBeVisible();

    // Slow the API down a little, like staging: the loop only showed when answers took a moment.
    await page.route("**/*", async (route) => {
        await new Promise((resolve) => setTimeout(resolve, 300));
        await route.continue();
    });
    const signInVisits: string[] = [];
    await page.getByLabel("Email").fill(email);
    await page.getByLabel("Password").fill(password);
    await page.getByRole("button", { name: "Sign in" }).click();
    await expect(
        page.getByRole("heading", { name: "Welcome, Nomsa Dlamini" }),
    ).toBeVisible();

    page.on("request", (r) => {
        if (new URL(r.url()).pathname === "/signin") signInVisits.push(r.url());
    });
    await page.waitForTimeout(2000);
    await expect(page).toHaveURL(/\/parent$/);
    expect(signInVisits).toEqual([]);
});
