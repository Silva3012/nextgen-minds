import { expect, test } from "@playwright/test";
import { generateNewProject } from "./helpers";

const password = "correct-horse-battery";
const pin = "2580"; // "1234" is refused as too easy.
const childName = "Thandi";

test("a child is stopped by a blocked word and by the daily limit, kindly", async ({
    page,
}) => {
    const email = `s21-${Date.now()}-${Math.random().toString(36).slice(2, 8)}@example.com`;

    await test.step("a parent signs up and adds a child", async () => {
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
    });

    await test.step("the child logs in", async () => {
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
    });

    const generate = page.getByRole("button", { name: "Generate my project" });

    await test.step("a blocked word gets a kind message and nothing is made", async () => {
        await page.getByRole("link", { name: "New project" }).first().click();
        await page
            .getByLabel(/something you noticed/i)
            .fill("I like to light a bonfire");
        await generate.click();

        await expect(
            page.getByText("Let's pick something safer to build."),
        ).toBeVisible();
        await expect(page).toHaveURL(/\/projects\/new$/);
    });

    await test.step("five projects are fine, the sixth waits for tomorrow", async () => {
        await page.getByLabel(/something you noticed/i).fill("");
        await page
            .getByRole("group", { name: "Interests" })
            .getByRole("button")
            .first()
            .click();
        for (let i = 0; i < 5; i++) {
            await generateNewProject(page);
            await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
            await page.goto("/projects/new");
            await page
                .getByRole("group", { name: "Interests" })
                .getByRole("button")
                .first()
                .click();
        }
        await generateNewProject(page);

        await expect(
            page.getByText(
                "That's all the new projects for today. Come back tomorrow!",
            ),
        ).toBeVisible();
        await expect(page).toHaveURL(/\/projects\/new$/);
    });
});
