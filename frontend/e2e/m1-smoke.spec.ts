import { expect, test } from "@playwright/test";
import { generateNewProject } from "./helpers";

const parentName = "Nomsa Dlamini";
const password = "correct-horse-battery";
const childName = "Lwazi";
const pin = "2580"; // "1234" is refused as too easy.

test("a parent signs up, a child logs in and out, and kid mode locks the parent area", async ({
    page,
}) => {
    let projectUrl = "";
    const email = `smoke-${Date.now()}-${Math.random().toString(36).slice(2, 8)}@example.com`;

    await test.step("parent signs up with consent", async () => {
        await page.goto("/signup");
        await page.getByLabel("Your name").fill(parentName);
        await page.getByLabel("Email").fill(email);
        await page.getByLabel("Password").fill(password);
        await page.getByLabel(/I am this child's parent or guardian/).check();
        await page.getByRole("button", { name: "Create account" }).click();

        await expect(page).toHaveURL(/\/parent$/);
        await expect(
            page.getByRole("heading", { name: `Welcome, ${parentName}` }),
        ).toBeVisible();
    });

    await test.step("parent adds a child", async () => {
        await page.getByLabel("First name or nickname").fill(childName);
        // The avatar and age-band radios are visually hidden (sr-only) behind styled labels, so
        // Playwright can't click them directly; click through, then prove the choice took.
        await page.getByLabel("Teal").check({ force: true });
        await expect(page.getByLabel("Teal")).toBeChecked();
        await page.getByText("9-10", { exact: true }).click();
        await expect(page.getByRole("radio", { name: "9-10" })).toBeChecked();
        await page.getByLabel("PIN (4 digits)").fill(pin);
        await page.getByLabel("Type the PIN again").fill(pin);
        await page.getByRole("button", { name: "Add child" }).click();

        await expect(
            page
                .getByRole("list", { name: "Your children" })
                .getByText(childName),
        ).toBeVisible();
    });

    await test.step("parent lets a child log in", async () => {
        await page.getByRole("button", { name: "Let a child log in" }).click();

        await expect(page).toHaveURL(/\/login\/child$/);
        await expect(
            page.getByRole("button", { name: childName }),
        ).toBeVisible();
    });

    await test.step("child picks their avatar and enters the PIN", async () => {
        await page.getByRole("button", { name: childName }).click();
        await expect(
            page.getByText(`${childName}, enter your secret PIN`),
        ).toBeVisible();
        for (const digit of pin) {
            await page
                .getByRole("button", { name: digit, exact: true })
                .click();
        }
        await page.getByRole("button", { name: "Let’s go" }).click();

        await expect(
            page.getByRole("heading", { name: `Hi ${childName}` }),
        ).toBeVisible();
    });

    await test.step("child asks for a project and sees it is ready", async () => {
        await page.getByRole("link", { name: "New project" }).first().click();
        await expect(
            page.getByRole("heading", { name: "What are you into?" }),
        ).toBeVisible();
        const generate = page.getByRole("button", {
            name: "Generate my project",
        });
        await expect(generate).toBeDisabled();
        const firstChip = page
            .getByRole("group", { name: "Interests" })
            .getByRole("button")
            .first();
        const interest = (await firstChip.innerText()).trim();
        await firstChip.click();
        await expect(generate).toBeEnabled();
        await generateNewProject(page);

        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
        await expect(
            page.getByText(`Your project idea · ${interest}`, { exact: true }),
        ).toBeVisible();
        projectUrl = page.url();
        await expect(page.getByRole("heading", { level: 1 })).toBeVisible();
        const missions = page.getByRole("list", { name: "Missions" });
        for (const tag of ["Create", "Discover", "Engineer", "Build", "Show"]) {
            await expect(
                missions.getByText(tag, { exact: true }).first(),
            ).toBeVisible();
        }
        await expect(page.getByText("You'll need")).toBeVisible();
        await expect(page.getByText("Time", { exact: true })).toBeVisible();
    });

    await test.step("child sends the project to a parent", async () => {
        await page.getByRole("button", { name: "Send to my parent" }).click();
        await expect(
            page.getByText("Sent! Your parent will check it."),
        ).toBeVisible();
        await expect(
            page.getByRole("button", { name: "Send to my parent" }),
        ).toHaveCount(0);
        await expect(
            page.getByRole("button", { name: "Give me a new idea" }),
        ).toHaveCount(0);
        await page.getByRole("link", { name: "Back home" }).click();
        await expect(
            page.getByRole("heading", { name: `Hi ${childName}` }),
        ).toBeVisible();
    });

    await test.step("child logs out and the picker shows again", async () => {
        await page.getByRole("button", { name: "Log out" }).click();

        await expect(page).toHaveURL(/\/login\/child$/);
        await expect(
            page.getByRole("button", { name: childName }),
        ).toBeVisible();
    });

    await test.step("the parent area is locked in kid mode", async () => {
        await page.goto("/parent");

        await expect(
            page.getByRole("heading", { name: "Grown-ups only" }),
        ).toBeVisible();
    });

    await test.step("parent unlocks it with the password", async () => {
        await page.getByLabel("Email").fill(email);
        await page.getByLabel("Password").fill(password);
        await page.getByRole("button", { name: "Open parent area" }).click();

        await expect(
            page.getByRole("heading", { name: `Welcome, ${parentName}` }),
        ).toBeVisible();
        await expect(
            page
                .getByRole("list", { name: "Your children" })
                .getByText(childName),
        ).toBeVisible();
    });
    await test.step("parent sees the waiting project and approves it", async () => {
        await expect(
            page.getByRole("link", { name: "1 waiting — review" }),
        ).toBeVisible();
        await page.getByRole("link", { name: "1 waiting — review" }).click();

        await expect(page).toHaveURL(/\/parent\/approvals$/);
        await expect(
            page.getByText(`${childName} wants to start`),
        ).toBeVisible();
        await expect(page.getByText("Safety check passed")).toBeVisible();
        const toggle = page.getByRole("button", {
            name: /View all \d+ missions/,
        });
        await expect(toggle).toHaveAttribute("aria-expanded", "false");
        await toggle.click();
        await expect(
            page.getByRole("button", { name: "Hide the missions" }),
        ).toHaveAttribute("aria-expanded", "true");

        await page.getByRole("button", { name: "Approve" }).click();

        await expect(
            page.getByText(`Approved. ${childName} can start soon.`),
        ).toBeVisible();
        await expect(page.getByRole("button", { name: "Approve" })).toHaveCount(
            0,
        );
        await expect(page.getByText("Nothing waiting.")).toBeVisible();
    });

    await test.step("the child sees that the parent said yes", async () => {
        await page.getByRole("link", { name: "My children" }).click();
        await page.getByRole("button", { name: "Let a child log in" }).click();
        await page.getByRole("button", { name: childName }).click();
        for (const digit of pin) {
            await page
                .getByRole("button", { name: digit, exact: true })
                .click();
        }
        await page.getByRole("button", { name: "Let’s go" }).click();
        await expect(
            page.getByRole("heading", { name: `Hi ${childName}` }),
        ).toBeVisible();

        await page.goto(projectUrl);
        await expect(
            page.getByText("Your parent said yes! You can start soon."),
        ).toBeVisible();
        await expect(
            page.getByRole("button", { name: /Send|new idea/ }),
        ).toHaveCount(0);
    });
});
