import { expect, test } from "@playwright/test";
import {
    addPhoto,
    childLogsIn,
    fillNewProject,
    generateNewProject,
    password,
    signUpAndLogInChild,
    uniqueEmail,
} from "./helpers";

test("every mission shows a coach question and the parent sees them before approving", async ({
    page,
}) => {
    const email = uniqueEmail("s33");
    let total = 0;
    let projectUrl = "";

    await test.step("the child makes a project and sends it", async () => {
        await signUpAndLogInChild(page, email, "Thandi");
        await fillNewProject(page);
        await generateNewProject(page);
        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
        projectUrl = page.url();
        await expect(
            page
                .getByRole("list", { name: "Missions" })
                .getByText(/\?$/)
                .first(),
        ).toBeVisible();
        await page.getByRole("button", { name: "Send to my parent" }).click();
        await expect(
            page.getByText("Sent! Your parent will check it."),
        ).toBeVisible();
    });

    await test.step("the parent sees a coach question for each mission", async () => {
        await page.getByRole("button", { name: "Log out" }).click();
        await page.goto("/parent/approvals");
        await page.getByLabel("Email").fill(email);
        await page.getByLabel("Password").fill(password);
        await page.getByRole("button", { name: "Open parent area" }).click();
        await page
            .getByRole("button", { name: /^View all \d+ missions/ })
            .click();
        const questions = page.locator("p", { hasText: /^Coach question:/ });
        total = await questions.count();
        expect(total).toBeGreaterThan(4);
        for (let i = 0; i < total; i++) {
            await expect(questions.nth(i)).toContainText(/\?$/);
        }
        await page.getByRole("button", { name: "Approve" }).first().click();
        await expect(page.getByText(/can start soon\./)).toBeVisible();
    });

    await test.step("the player shows the coach card on every mission", async () => {
        await childLogsIn(page, "Thandi");
        await page.goto(projectUrl);
        await page.getByRole("button", { name: "Start missions" }).click();
        await expect(page).toHaveURL(/\/missions\/[0-9a-f-]{36}$/);
        for (let n = 1; n <= total; n++) {
            await expect(
                page.getByText(new RegExp(`· Mission ${n} of ${total}$`)),
            ).toBeVisible();
            const card = page.getByRole("complementary", {
                name: "Think about this",
            });
            await expect(card).toBeVisible();
            await expect(card).toContainText(/\?$/);
            await expect(card.locator("input, textarea")).toHaveCount(0);
            await addPhoto(page);
            await page.getByRole("button", { name: "Finish mission" }).click();
        }
    });
});
