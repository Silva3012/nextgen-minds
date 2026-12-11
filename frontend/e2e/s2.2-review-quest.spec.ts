import { expect, test } from "@playwright/test";
import { generateNewProject } from "./helpers";

const pin = "2580";
const childName = "Thandi";

test("a child asks for a new idea, then sends the new one; a second tab is told kindly", async ({
    page,
    context,
}) => {
    const email = `s22-${Date.now()}-${Math.random().toString(36).slice(2, 8)}@example.com`;
    await page.goto("/signup");
    await page.getByLabel("Your name").fill("Nomsa Dlamini");
    await page.getByLabel("Email").fill(email);
    await page.getByLabel("Password").fill("correct-horse-battery");
    await page.getByLabel(/I am this child's parent or guardian/).check();
    await page.getByRole("button", { name: "Create account" }).click();
    await expect(page).toHaveURL(/\/parent$/);
    await page.getByLabel("First name or nickname").fill(childName);
    await page.getByLabel("Teal").check({ force: true });
    await page.getByText("9-10", { exact: true }).click();
    await page.getByLabel("PIN (4 digits)").fill(pin);
    await page.getByLabel("Type the PIN again").fill(pin);
    await page.getByRole("button", { name: "Add child" }).click();
    await page.getByRole("button", { name: "Let a child log in" }).click();
    await page.getByRole("button", { name: childName }).click();
    for (const digit of pin) {
        await page.getByRole("button", { name: digit, exact: true }).click();
    }
    await page.getByRole("button", { name: "Let’s go" }).click();
    await expect(
        page.getByRole("heading", { name: `Hi ${childName}` }),
    ).toBeVisible();

    await page.goto("/projects/new");
    await page
        .getByRole("group", { name: "Interests" })
        .getByRole("button")
        .first()
        .click();
    await generateNewProject(page);
    await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
    const firstUrl = page.url();
    const send = page.getByRole("button", { name: "Send to my parent" });
    await expect(send).toBeVisible();

    let secondUrl = "";

    await test.step("a new idea replaces the first project", async () => {
        await page.getByRole("button", { name: "Give me a new idea" }).click();
        await expect(page).not.toHaveURL(firstUrl, { timeout: 30_000 });
        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
        secondUrl = page.url();
        await expect(send).toBeVisible();

        await page.goto(firstUrl);
        await expect(
            page.getByText("You asked for a new idea instead."),
        ).toBeVisible();
        await expect(send).toHaveCount(0);
    });

    await test.step("a second tab sending the same project is told kindly", async () => {
        const other = await context.newPage();
        await other.goto(secondUrl);
        await expect(
            other.getByRole("button", { name: "Send to my parent" }),
        ).toBeVisible();
        await page.goto(secondUrl);
        await send.click();
        await expect(
            page.getByText("Sent! Your parent will check it."),
        ).toBeVisible();

        await other.getByRole("button", { name: "Send to my parent" }).click();
        await expect(
            other.getByText("Sent! Your parent will check it."),
        ).toBeVisible();
        await expect(
            other.getByRole("button", { name: "Give me a new idea" }),
        ).toHaveCount(0);
    });
});
