import fs from "node:fs";
import path from "node:path";
import { expect, test, type Download } from "@playwright/test";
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

const childName = "Lindiwe";

/** Checks the file is a real PDF. Set S43_PDF_DIR to keep a copy for a visual check. */
async function expectPdf(download: Download, keepAs: string) {
    expect(download.suggestedFilename()).toMatch(/\.pdf$/);
    const file = await download.path();
    const bytes = fs.readFileSync(file);
    expect(bytes.subarray(0, 4).toString("latin1")).toBe("%PDF");
    expect(bytes.length).toBeGreaterThan(1000);
    if (process.env.S43_PDF_DIR) {
        await download.saveAs(path.join(process.env.S43_PDF_DIR, keepAs));
    }
}

test("a finished Quest shows on My projects with its stamp and downloads as a PDF", async ({
    page,
}) => {
    test.setTimeout(90_000);
    const email = uniqueEmail("s43");
    let total = 0;
    const checkLink = page
        .getByRole("navigation", { name: "Parent" })
        .getByRole("link", { name: /^Check work/ });

    await test.step("a fresh child sees the empty state", async () => {
        await signUpAndLogInChild(page, email, childName);
        await page
            .getByRole("navigation")
            .getByRole("link", { name: "My projects" })
            .click();
        await expect(page).toHaveURL(/\/portfolio$/);
        await expect(
            page.getByRole("heading", { name: "My projects" }),
        ).toBeVisible();
        await expect(page.getByText(/No projects yet\./)).toBeVisible();
        await page.getByRole("link", { name: "Start one from Home." }).click();
        await expect(page).toHaveURL(/\/$/);
    });

    await test.step("the child finishes a whole Quest with photos", async () => {
        await fillNewProject(page);
        await generateNewProject(page);
        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
        const projectUrl = page.url();
        await page.getByRole("button", { name: "Send to my parent" }).click();
        await expect(
            page.getByText("Sent! Your parent will check it."),
        ).toBeVisible();
        await parentApprovesFirst(page, email);
        await childLogsIn(page, childName);
        await page.goto(projectUrl);
        await page.getByRole("button", { name: "Start missions" }).click();
        const header = page.getByText(/· Mission 1 of \d+$/);
        await expect(header).toBeVisible();
        total = Number(
            /of (\d+)$/.exec((await header.innerText()).trim())?.[1],
        );
        for (let n = 1; n <= total; n++) {
            await expect(
                page.getByText(new RegExp(`· Mission ${n} of ${total}$`)),
            ).toBeVisible();
            await addPhoto(page);
            await page.getByRole("button", { name: "Finish mission" }).click();
        }
        await expect(page.getByText(/^You finished .+!$/)).toBeVisible();
    });

    await test.step("the parent confirms all the work (this earns the stamp)", async () => {
        await page.getByRole("link", { name: "Back home" }).click();
        await parentLogsIn(page, email);
        await checkLink.click();
        for (let left = total - 1; left > 0; left--) {
            await page.getByRole("button", { name: "Confirm" }).first().click();
            await expect(page.getByRole("article")).toHaveCount(left - 1);
        }
    });

    await test.step("Home 'See my portfolio' opens the project card", async () => {
        await childLogsIn(page, childName);
        await page.getByRole("link", { name: "See my portfolio" }).click();
        await expect(page).toHaveURL(/\/portfolio$/);
        const card = page.getByRole("listitem").filter({
            has: page.getByText("Finished", { exact: true }),
        });
        await expect(card).toHaveCount(1);
        await expect(card.getByText("Quest stamp")).toBeVisible();
        await expect(
            card.getByRole("img", { name: /^Photo of your work on / }),
        ).toBeVisible();
        for (const pillar of [
            "Create",
            "Discover",
            "Engineer",
            "Build",
            "Show",
        ]) {
            await expect(
                card.getByRole("listitem", { name: `${pillar}: done` }),
            ).toBeVisible();
        }
        await expect(
            card.getByRole("listitem", { name: /not yet/ }),
        ).toHaveCount(0);
    });

    await test.step("Export portfolio (PDF) downloads a real PDF", async () => {
        const link = page.getByRole("link", { name: "Export portfolio (PDF)" });
        const box = await link.boundingBox();
        expect(box?.height ?? 0).toBeGreaterThan(43);
        const [download] = await Promise.all([
            page.waitForEvent("download"),
            link.click(),
        ]);
        await expectPdf(download, "child-portfolio.pdf");
        await expect(page).toHaveURL(/\/portfolio$/);
        if (process.env.S43_PDF_DIR) {
            await page.screenshot({
                path: path.join(process.env.S43_PDF_DIR, "portfolio-phone.png"),
                fullPage: true,
            });
        }
    });

    await test.step("the parent downloads the child's portfolio PDF from My children", async () => {
        await parentLogsIn(page, email);
        await page.getByRole("link", { name: "My children" }).click();
        const link = page.getByRole("link", {
            name: `Download portfolio (PDF) for ${childName}`,
        });
        const [download] = await Promise.all([
            page.waitForEvent("download"),
            link.click(),
        ]);
        await expectPdf(download, "parent-portfolio.pdf");
    });
});
