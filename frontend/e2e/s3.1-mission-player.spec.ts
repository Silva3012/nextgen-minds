import { expect, test, type Page } from "@playwright/test";
import {
    fillNewProject,
    generateNewProject,
    password,
    pin,
    signUpAndLogInChild,
    uniqueEmail,
} from "./helpers";

const childName = "Thandi";

async function childLogsIn(page: Page) {
    await page.goto("/parent");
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

async function parentApproves(page: Page, email: string) {
    await page.getByRole("button", { name: "Log out" }).click();
    await page.goto("/parent/approvals");
    await page.getByLabel("Email").fill(email);
    await page.getByLabel("Password").fill(password);
    await page.getByRole("button", { name: "Open parent area" }).click();
    await expect(page).toHaveURL(/\/parent\/approvals$/);
    await page.getByRole("button", { name: "Approve" }).first().click();
    await expect(page.getByText(/can start soon\./)).toBeVisible();
}

test("a child starts missions, finishes them one by one and sees the finished screen", async ({
    page,
}) => {
    const email = uniqueEmail("s31");
    let projectUrl = "";
    let total = 0;

    await test.step("the child makes a project and sends it", async () => {
        await signUpAndLogInChild(page, email, childName);
        await fillNewProject(page);
        await generateNewProject(page);
        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
        projectUrl = page.url();
        await page.getByRole("button", { name: "Send to my parent" }).click();
        await expect(
            page.getByText("Sent! Your parent will check it."),
        ).toBeVisible();
        await page.goto("/");
        await expect(page.getByText("Current project")).toHaveCount(0);
    });

    await test.step("the parent approves it", async () => {
        await parentApproves(page, email);
    });

    await test.step("the child sees Start missions and opens the player", async () => {
        await childLogsIn(page);
        await page.goto(projectUrl);
        const start = page.getByRole("button", { name: "Start missions" });
        await expect(start).toBeVisible();
        await start.click();
        await expect(page).toHaveURL(/\/missions\/[0-9a-f-]{36}$/);
        const header = page.getByText(/· Mission 1 of \d+$/);
        await expect(header).toBeVisible();
        total = Number((await header.innerText()).match(/of (\d+)/)?.[1]);
        expect(total).toBeGreaterThanOrEqual(5);
        await expect(
            page.getByRole("link", { name: "Save and exit" }),
        ).toBeVisible();
        await expect(page.getByRole("list", { name: "Steps" })).toBeVisible();
        const finish = page.getByRole("button", { name: "Finish mission" });
        expect((await finish.boundingBox())?.height ?? 0).toBeGreaterThan(43);
    });

    await test.step("finishing a mission moves to the next one", async () => {
        await page.getByRole("button", { name: "Finish mission" }).click();
        await expect(page.getByText(/· Mission 2 of \d+$/)).toBeVisible();
    });

    await test.step("Home shows Continue mission with the right number", async () => {
        await page.getByRole("link", { name: "Save and exit" }).click();
        await expect(page).toHaveURL(/\/$/);
        await expect(page.getByText(`Mission 2 of ${total} ·`)).toBeVisible();
        await page.getByRole("link", { name: "Continue mission" }).click();
        await expect(page.getByText(/· Mission 2 of \d+$/)).toBeVisible();
    });

    await test.step("the child finishes all missions and sees the finished screen", async () => {
        for (let n = 2; n <= total; n++) {
            await expect(
                page.getByText(new RegExp(`· Mission ${n} of ${total}$`)),
            ).toBeVisible();
            await page.getByRole("button", { name: "Finish mission" }).click();
        }
        await expect(page.getByText(/^You finished .+!$/)).toBeVisible();
        await page.getByRole("link", { name: "Back home" }).click();
        await expect(page).toHaveURL(/\/$/);
        await expect(
            page.getByRole("heading", { name: `Hi ${childName}` }),
        ).toBeVisible();
        await expect(page.getByText("Current project")).toHaveCount(0);
        await expect(
            page.getByRole("link", { name: "Continue mission" }),
        ).toHaveCount(0);
    });
});
