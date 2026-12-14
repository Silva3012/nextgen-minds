import { expect, test } from "@playwright/test";
import {
    addPhoto,
    fillNewProject,
    generateNewProject,
    childLogsIn,
    parentApprovesFirst,
    signUpAndLogInChild,
    uniqueEmail,
} from "./helpers";

const childName = "Thandi";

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
        await parentApprovesFirst(page, email);
    });

    await test.step("the child sees Start missions and opens the player", async () => {
        await childLogsIn(page, childName);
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
        await addPhoto(page);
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
            await addPhoto(page);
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
