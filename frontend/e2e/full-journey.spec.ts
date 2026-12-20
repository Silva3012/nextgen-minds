import { readFileSync } from "node:fs";
import { expect, test } from "@playwright/test";
import {
    addPhoto,
    childLogsIn,
    fillNewProject,
    generateNewProject,
    parentApprovesFirst,
    parentLogsIn,
    signUpAndLogInChild,
    uniqueEmail,
} from "./helpers";

/**
 * S5.3, the launch checklist: one family goes the whole way, from sign-up to
 * the data export, against the real API and database (fake AI provider).
 */

const childName = "Thandi";

test("a family goes the whole way, from sign-up to the data export", async ({
    page,
}) => {
    test.setTimeout(300_000);
    const email = uniqueEmail("s53");
    const parentNav = page.getByRole("navigation", { name: "Parent" });
    let total = 0;
    let title = "";

    await test.step("a parent signs up with consent, adds a child, and the child logs in with the PIN", async () => {
        await signUpAndLogInChild(page, email, childName);
    });

    await test.step("the child picks interests and a Quest is generated", async () => {
        await fillNewProject(page);
        await generateNewProject(page);
        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
        title = (
            await page.getByRole("heading", { level: 1 }).innerText()
        ).trim();
        expect(title.length).toBeGreaterThan(0);
    });

    const projectUrl = () => page.url();
    let url = "";

    await test.step("the child sends it to the parent, who approves it", async () => {
        url = projectUrl();
        await page.getByRole("button", { name: "Send to my parent" }).click();
        await expect(
            page.getByText("Sent! Your parent will check it."),
        ).toBeVisible();
        await parentApprovesFirst(page, email);
    });

    await test.step("the child does every mission with a photo, and a reflection on one", async () => {
        await childLogsIn(page, childName);
        await page.goto(url);
        await page.getByRole("button", { name: "Start missions" }).click();
        const header = page.getByText(/· Mission 1 of \d+$/);
        await expect(header).toBeVisible();
        total = Number(
            /of (\d+)$/.exec((await header.innerText()).trim())?.[1],
        );
        expect(total).toBeGreaterThanOrEqual(5);
        for (let n = 1; n <= total; n++) {
            await expect(
                page.getByText(new RegExp(`· Mission ${n} of ${total}$`)),
            ).toBeVisible();
            await addPhoto(page);
            if (n === 1) {
                await page
                    .getByLabel("What surprised you?")
                    .fill("The paper folded the other way than I thought.");
                await page
                    .getByRole("button", { name: "Save", exact: true })
                    .click();
                await expect(page.getByText("Saved.")).toBeVisible();
            }
            await page.getByRole("button", { name: "Finish mission" }).click();
        }
        await expect(page.getByText(/^You finished .+!$/)).toBeVisible();
        await page.getByRole("link", { name: "Back home" }).click();
    });

    await test.step("the parent confirms the work on Check work", async () => {
        await parentLogsIn(page, email);
        await parentNav.getByRole("link", { name: /^Check work/ }).click();
        await expect(page).toHaveURL(/\/parent\/check-work$/);
        await expect(page.getByRole("article")).toHaveCount(total - 1);
        for (let left = total - 1; left > 0; left--) {
            await page.getByRole("button", { name: "Confirm" }).first().click();
            await expect(page.getByRole("article")).toHaveCount(left - 1);
        }
        await expect(
            page.getByText("Nothing to check right now."),
        ).toBeVisible();
    });

    await test.step("the child sees levels, badges and the Quest stamp on My projects", async () => {
        await childLogsIn(page, childName);
        const pillars = page.getByRole("region", { name: "My four pillars" });
        for (const pillar of ["Create", "Discover", "Engineer", "Build"]) {
            await expect(
                pillars.getByText(pillar, { exact: true }),
            ).toBeVisible();
        }
        const badges = page.getByRole("region", { name: "My badges" });
        await expect(badges.getByText("First mission")).toBeVisible();
        await expect(badges.getByText("Quest stamp")).toBeVisible();

        await page
            .getByRole("navigation")
            .getByRole("link", { name: "My projects" })
            .click();
        await expect(page).toHaveURL(/\/portfolio$/);
        const card = page.getByRole("listitem").filter({
            has: page.getByText("Finished", { exact: true }),
        });
        await expect(card).toHaveCount(1);
        await expect(card.getByText("Quest stamp")).toBeVisible();
        await expect(
            card.getByRole("listitem", { name: "Show: done" }),
        ).toBeVisible();
    });

    await test.step("the portfolio downloads as a real PDF", async () => {
        const [download] = await Promise.all([
            page.waitForEvent("download"),
            page.getByRole("link", { name: "Export portfolio (PDF)" }).click(),
        ]);
        expect(download.suggestedFilename()).toMatch(/\.pdf$/);
        const bytes = readFileSync(await download.path());
        expect(bytes.subarray(0, 4).toString("latin1")).toBe("%PDF");
        expect(bytes.length).toBeGreaterThan(1000);
    });

    await test.step("the parent rates the project", async () => {
        await parentLogsIn(page, email);
        await parentNav.getByRole("link", { name: "My children" }).click();
        await expect(page).toHaveURL(/\/parent$/);
        const section = page.getByRole("region", {
            name: "How did these projects go?",
        });
        await expect(section.getByRole("heading", { level: 3 })).toHaveText(
            title,
        );
        await section
            .locator("label")
            .filter({ has: page.getByRole("radio", { name: "5 stars" }) })
            .click();
        await section
            .getByLabel("Comment (optional)")
            .fill("My child loved it.");
        await section.getByRole("button", { name: "Save" }).click();
        await expect(
            section.getByText(`You gave ${title} 5 stars`),
        ).toBeVisible();
    });

    await test.step("the parent exports the family data as a ZIP", async () => {
        await parentNav.getByRole("link", { name: "Settings" }).click();
        await expect(page).toHaveURL(/\/parent\/settings$/);
        const [download] = await Promise.all([
            page.waitForEvent("download"),
            page
                .getByRole("button", { name: "Download my family's data" })
                .click(),
        ]);
        expect(download.suggestedFilename()).toMatch(
            /^nextgen-minds-family-\d{4}-\d{2}-\d{2}\.zip$/,
        );
        const bytes = readFileSync(await download.path());
        // A ZIP starts with "PK" and ends with an end-of-directory record.
        expect(bytes.subarray(0, 2).toString("latin1")).toBe("PK");
        expect(bytes.includes(Buffer.from([0x50, 0x4b, 0x05, 0x06]))).toBe(
            true,
        );
        await expect(
            page.getByText("Your download has started."),
        ).toBeVisible();
    });
});
