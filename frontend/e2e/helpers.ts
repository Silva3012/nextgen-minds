import path from "node:path";
import { expect, type Page } from "@playwright/test";

/**
 * Presses "Generate my project". Another family may already have an approved
 * project for the same picks (S2.4), so the library offer can appear first.
 * Tests that are about making a new project press "Make a new one".
 * Only for requests without "something you noticed": with noticed text the app
 * skips the library match call, and this helper would wait for it until it times out.
 */
export async function generateNewProject(page: Page) {
    const match = page.waitForResponse((r) =>
        r.url().includes("/quest-library/match"),
    );
    await page.getByRole("button", { name: "Generate my project" }).click();
    if ((await match).status() === 200) {
        await page.getByRole("button", { name: "Make a new one" }).click();
    }
}

export const password = "correct-horse-battery";
export const pin = "2580";

/** Signs a new parent up, adds one child and logs that child in on this browser. */
export async function signUpAndLogInChild(
    page: Page,
    email: string,
    childName: string,
) {
    await page.goto("/signup");
    await page.getByLabel("Your name").fill("Nomsa Dlamini");
    await page.getByLabel("Email").fill(email);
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
    await page.getByRole("button", { name: "Let a child log in" }).click();
    await page.getByRole("button", { name: childName }).click();
    for (const digit of pin) {
        await page.getByRole("button", { name: digit, exact: true }).click();
    }
    await page.getByRole("button", { name: "Let’s go" }).click();
    await expect(
        page.getByRole("heading", { name: `Hi ${childName}` }),
    ).toBeVisible();
}

export function uniqueEmail(prefix: string) {
    return `${prefix}-${Date.now()}-${Math.random().toString(36).slice(2, 8)}@example.com`;
}

/**
 * Opens New project, picks an interest and a time that other specs rarely use.
 * The chips are random, so a later child passes the interest an earlier child picked
 * and the helper asks for other chips until it shows. Returns the interest picked.
 */
export async function fillNewProject(
    page: Page,
    interest?: string,
): Promise<string> {
    await page.goto("/projects/new");
    const chips = page.getByRole("group", { name: "Interests" });
    await expect(chips.getByRole("button").first()).toBeVisible();
    let chip = chips.getByRole("button").first();
    if (interest) {
        chip = chips.getByRole("button", { name: interest, exact: true });
        for (let i = 0; i < 10 && !(await chip.isVisible()); i++) {
            await page.getByRole("button", { name: "Show me others" }).click();
        }
        if (!(await chip.isVisible())) {
            throw new Error(
                `The interest "${interest}" never showed in the chips after 10 reshuffles.`,
            );
        }
    }
    const picked = (await chip.innerText()).trim();
    await chip.click();
    await page.getByRole("button", { name: "Change" }).click();
    await page.getByLabel("How many sessions?").selectOption("4");
    await page.getByLabel("Minutes each").selectOption("30");
    return picked;
}

/** From a parent session on this browser, lets the named child log in with the PIN. */
export async function childLogsIn(page: Page, name: string) {
    await page.goto("/parent");
    await page.getByRole("button", { name: "Let a child log in" }).click();
    await page.getByRole("button", { name }).click();
    for (const digit of pin) {
        await page.getByRole("button", { name: digit, exact: true }).click();
    }
    await page.getByRole("button", { name: "Let’s go" }).click();
    await expect(
        page.getByRole("heading", { name: `Hi ${name}` }),
    ).toBeVisible();
}

/** Logs the child out and opens the parent's Approvals page with the parent password. */
export async function parentLogsIn(page: Page, email: string) {
    await page.getByRole("button", { name: "Log out" }).click();
    await page.goto("/parent/approvals");
    await page.getByLabel("Email").fill(email);
    await page.getByLabel("Password").fill(password);
    await page.getByRole("button", { name: "Open parent area" }).click();
    await expect(page).toHaveURL(/\/parent\/approvals$/);
}

/** Logs the child out, signs the parent in and approves the first waiting project. */
export async function parentApprovesFirst(page: Page, email: string) {
    await parentLogsIn(page, email);
    await page.getByRole("button", { name: "Approve" }).first().click();
    await expect(page.getByText(/can start soon\./)).toBeVisible();
}

const photoFixture = path.join(__dirname, "fixtures", "work.jpg");

/** Adds the fixture photo to the mission on screen and waits until its thumbnail shows. */
export async function addPhoto(page: Page) {
    const thumbnails = page.getByRole("img", { name: /^Photo \d$/ });
    const before = await thumbnails.count();
    await page.getByTestId("photo-input").setInputFiles(photoFixture);
    await expect(thumbnails).toHaveCount(before + 1);
}
