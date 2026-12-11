import { expect, test, type Page } from "@playwright/test";
import { generateNewProject } from "./helpers";

const password = "correct-horse-battery";
const childName = "Zanele";
const pin = "2580";

async function childPicksAndLogsIn(page: Page) {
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

async function sendOneProject(page: Page): Promise<string> {
    await page.goto("/projects/new");
    await page
        .getByRole("group", { name: "Interests" })
        .getByRole("button")
        .first()
        .click();
    await generateNewProject(page);
    await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
    const url = page.url();
    await page.getByRole("button", { name: "Send to my parent" }).click();
    await expect(
        page.getByText("Sent! Your parent will check it."),
    ).toBeVisible();
    return url;
}

test("a parent answers two waiting projects; a second tab is told kindly; the gate and sign-in hold", async ({
    page,
    context,
    browser,
}) => {
    const email = `s23-${Date.now()}-${Math.random().toString(36).slice(2, 8)}@example.com`;
    let firstUrl = "";
    let secondUrl = "";

    await test.step("set up a family with a child who sent two projects", async () => {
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
            page
                .getByRole("list", { name: "Your children" })
                .getByText(childName),
        ).toBeVisible();
        await childPicksAndLogsIn(page);
        firstUrl = await sendOneProject(page);
        secondUrl = await sendOneProject(page);
        expect(secondUrl).not.toBe(firstUrl);
    });

    await test.step("a child session on the approvals page sees the gate", async () => {
        await page.goto("/parent/approvals");
        await expect(
            page.getByRole("heading", { name: "Grown-ups only" }),
        ).toBeVisible();
        await expect(page.getByRole("button", { name: "Approve" })).toHaveCount(
            0,
        );
        await page.goto("/");
        await page.getByRole("button", { name: "Log out" }).click();
        await page.goto("/parent/approvals");
        await expect(
            page.getByRole("heading", { name: "Grown-ups only" }),
        ).toBeVisible();
        await page.getByLabel("Email").fill(email);
        await page.getByLabel("Password").fill(password);
        await page.getByRole("button", { name: "Open parent area" }).click();
        await expect(page).toHaveURL(/\/parent\/approvals$/);
    });

    await test.step("both cards show, with badge, keyboard toggle and 44 px targets", async () => {
        await expect(page.getByText(`${childName} wants to start`)).toHaveCount(
            2,
        );
        await expect(
            page.getByRole("link", { name: /Approvals\s*2\s*waiting/ }),
        ).toBeVisible();
        const approve = page.getByRole("button", { name: "Approve" }).first();
        const reject = page
            .getByRole("button", { name: "Ask for a new idea" })
            .first();
        for (const target of [approve, reject]) {
            const box = await target.boundingBox();
            expect(box?.height ?? 0).toBeGreaterThanOrEqual(44);
            expect(box?.width ?? 0).toBeGreaterThanOrEqual(44);
        }
        const toggle = page
            .getByRole("button", { name: /View all \d+ missions/ })
            .first();
        const toggleBox = await toggle.boundingBox();
        expect(toggleBox?.height ?? 0).toBeGreaterThanOrEqual(44);
        await toggle.focus();
        await page.keyboard.press("Enter");
        await expect(
            page.getByRole("button", { name: "Hide the missions" }),
        ).toHaveAttribute("aria-expanded", "true");
        await page.keyboard.press("Space");
        await expect(
            page.getByRole("button", { name: /View all \d+ missions/ }),
        ).toHaveCount(2);
    });

    await test.step("a second tab answering the same card gets the kind message", async () => {
        const other = await context.newPage();
        await other.goto("/parent/approvals");
        await expect(
            other.getByText(`${childName} wants to start`),
        ).toHaveCount(2);
        // Tab 1 approves the first card (newest first, whichever it is).
        await page.getByRole("button", { name: "Approve" }).first().click();
        await expect(
            page.getByText(`Approved. ${childName} can start soon.`),
        ).toBeVisible();
        await expect(page.getByText(`${childName} wants to start`)).toHaveCount(
            1,
        );
        // Tab 2 still shows both cards; approve the same (first) one.
        await other.getByRole("button", { name: "Approve" }).first().click();
        await expect(
            other.getByText("This project was already answered."),
        ).toBeVisible();
        await expect(
            other.getByText(`${childName} wants to start`),
        ).toHaveCount(1);
        await other.close();
    });

    await test.step("the other project is rejected", async () => {
        await page
            .getByRole("button", { name: "Ask for a new idea" })
            .first()
            .click();
        await expect(
            page.getByText(`${childName} will be asked for a new idea.`),
        ).toBeVisible();
        await expect(page.getByText("Nothing waiting.")).toBeVisible();
    });

    await test.step("the child sees one yes and one new-idea outcome", async () => {
        await page.goto("/parent");
        await childPicksAndLogsIn(page);
        const seen: string[] = [];
        for (const url of [firstUrl, secondUrl]) {
            await page.goto(url);
            const yes = page.getByText(
                "Your parent said yes! You can start soon.",
            );
            const no = page.getByText("Your parent asked for a new idea.");
            await expect(yes.or(no)).toBeVisible();
            seen.push((await yes.count()) > 0 ? "yes" : "no");
            if (seen[seen.length - 1] === "no") {
                await expect(
                    page.getByRole("link", { name: "New project" }).first(),
                ).toBeVisible();
            }
            await expect(
                page.getByRole("button", { name: "Send to my parent" }),
            ).toHaveCount(0);
        }
        expect([...seen].sort()).toEqual(["no", "yes"]);
    });

    await test.step("signed out, the approvals page goes to sign in", async () => {
        const fresh = await browser.newContext();
        const anon = await fresh.newPage();
        await anon.goto("http://localhost:3000/parent/approvals");
        await expect(anon).toHaveURL(/\/signin/);
        await fresh.close();
    });
});
