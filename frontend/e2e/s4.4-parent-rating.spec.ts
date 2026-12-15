import { expect, test, type Locator } from "@playwright/test";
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

const childName = "Zanele";
const sectionName = "How did these projects go?";

test("a family with no finished project does not see the rating section", async ({
    page,
}) => {
    const listed = page.waitForResponse(
        (r) => r.url().includes("/parent/ratings") && r.status() === 200,
    );
    await page.goto("/signup");
    await page.getByLabel("Your name").fill("Nomsa Dlamini");
    await page.getByLabel("Email").fill(uniqueEmail("s44-empty"));
    await page.getByLabel("Password").fill("correct-horse-battery");
    await page.getByLabel(/I am this child's parent or guardian/).check();
    await page.getByRole("button", { name: "Create account" }).click();
    await expect(page).toHaveURL(/\/parent$/);
    await listed;
    await expect(
        page.getByRole("heading", { name: "My children" }),
    ).toBeVisible();
    await expect(page.getByRole("heading", { name: sectionName })).toHaveCount(
        0,
    );
});

test("a parent rates a finished project, then changes the rating", async ({
    page,
}) => {
    test.setTimeout(120_000);
    const email = uniqueEmail("s44");
    let total = 0;
    let title = "";

    await test.step("the child finishes a whole project", async () => {
        await signUpAndLogInChild(page, email, childName);
        await fillNewProject(page);
        await generateNewProject(page);
        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
        title = (
            await page.getByRole("heading", { level: 1 }).innerText()
        ).trim();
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
        await page.getByRole("link", { name: "Back home" }).click();
    });

    const section = page.getByRole("region", { name: sectionName });

    await test.step("the parent sees the section on My children", async () => {
        await parentLogsIn(page, email);
        await page.getByRole("link", { name: "My children" }).click();
        await expect(page).toHaveURL(/\/parent$/);
        await expect(
            page.getByRole("heading", { name: sectionName }),
        ).toBeVisible();
        await expect(section.getByText(childName)).toBeVisible();
        await expect(section.getByRole("heading", { level: 3 })).toHaveText(
            title,
        );
    });

    await test.step("star pills are at least 44 px", async () => {
        const stars = section.getByRole("radio");
        await expect(stars).toHaveCount(5);
        for (const label of [
            "1 star",
            "2 stars",
            "3 stars",
            "4 stars",
            "5 stars",
        ]) {
            const pill = section
                .locator("label")
                .filter({ has: page.getByRole("radio", { name: label }) });
            const box = await pill.boundingBox();
            expect(box?.height ?? 0).toBeGreaterThan(43);
            expect(box?.width ?? 0).toBeGreaterThan(43);
        }
        const save = await section
            .getByRole("button", { name: "Save" })
            .boundingBox();
        expect(save?.height ?? 0).toBeGreaterThan(43);
    });

    await test.step("a comment with an email is refused and nothing is saved", async () => {
        await starPill(section, "4 stars").click();
        await section
            .getByLabel("Comment (optional)")
            .fill("Great, write to me at mum@example.com");
        await section.getByRole("button", { name: "Save" }).click();
        await expect(
            section.getByText("Please leave out email addresses and links."),
        ).toBeVisible();
        await expect(section.getByText(/^You gave /)).toHaveCount(0);
        await page.reload();
        await expect(section.getByRole("radio")).toHaveCount(5);
        await expect(section.getByText(/^You gave /)).toHaveCount(0);
    });

    await test.step("a good comment saves and the item shows as rated", async () => {
        await starPill(section, "4 stars").click();
        await section
            .getByLabel("Comment (optional)")
            .fill("My child loved the building part. It took 3 sessions.");
        await section.getByRole("button", { name: "Save" }).click();
        await expect(
            section.getByText(`You gave ${title} 4 stars`),
        ).toBeVisible();
        await expect(section.getByRole("radio")).toHaveCount(0);
    });

    await test.step("the rating is still there after a reload", async () => {
        await page.reload();
        await expect(
            section.getByText(`You gave ${title} 4 stars`),
        ).toBeVisible();
    });

    await test.step("Change shows the form with the old values, and 5 stars replaces the rating", async () => {
        await section
            .getByRole("button", { name: `Change rating for ${title}` })
            .click();
        await expect(
            section.getByRole("radio", { name: "4 stars" }),
        ).toBeChecked();
        await expect(section.getByLabel("Comment (optional)")).toHaveValue(
            "My child loved the building part. It took 3 sessions.",
        );
        await starPill(section, "5 stars").click();
        await section.getByRole("button", { name: "Save" }).click();
        await expect(
            section.getByText(`You gave ${title} 5 stars`),
        ).toBeVisible();
        await expect(section.getByText(/You gave .* 4 stars/)).toHaveCount(0);
    });
});

/** Click the visible pill, as a parent would; the radio inside it is visually hidden. */
function starPill(section: Locator, name: string): Locator {
    return section
        .locator("label")
        .filter({ has: section.page().getByRole("radio", { name }) });
}
