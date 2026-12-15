import { expect, test } from "@playwright/test";
import {
    childLogsIn,
    fillNewProject,
    generateNewProject,
    parentApprovesFirst,
    signUpAndLogInChild,
    uniqueEmail,
} from "./helpers";

test("Listen reads the steps and then the coach question shown on the card", async ({
    page,
}) => {
    await page.addInitScript(() => {
        const calls: string[] = [];
        const w = window as unknown as Record<string, unknown>;
        w.__speech = calls;
        w.SpeechSynthesisUtterance = class {
            text: string;
            onend: (() => void) | null = null;
            onerror: (() => void) | null = null;
            constructor(text: string) {
                this.text = text;
            }
        };
        Object.defineProperty(window, "speechSynthesis", {
            configurable: true,
            value: {
                speak: (u: { text: string }) => calls.push(u.text),
                cancel: () => undefined,
            },
        });
    });

    const email = uniqueEmail("s33r");
    await signUpAndLogInChild(page, email, "Thandi");
    await fillNewProject(page);
    await generateNewProject(page);
    await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
    const projectUrl = page.url();
    await page.getByRole("button", { name: "Send to my parent" }).click();
    await expect(
        page.getByText("Sent! Your parent will check it."),
    ).toBeVisible();
    await parentApprovesFirst(page, email);
    await childLogsIn(page, "Thandi");
    await page.goto(projectUrl);
    await page.getByRole("button", { name: "Start missions" }).click();
    await expect(page).toHaveURL(/\/missions\/[0-9a-f-]{36}$/);

    const card = page.getByRole("complementary", { name: "Think about this" });
    await expect(card).toBeVisible();
    const question = (await card.locator("p").innerText()).trim();
    expect(question).toMatch(/\?$/);
    await expect(card.locator("input, textarea, button")).toHaveCount(0);

    await page.getByRole("button", { name: "Listen to the steps" }).click();
    await expect
        .poll(() =>
            page.evaluate(
                () =>
                    (window as unknown as { __speech: string[] }).__speech.at(
                        -1,
                    ) ?? "",
            ),
        )
        .toMatch(/Think about this: /);
    const spoken = await page.evaluate(
        () => (window as unknown as { __speech: string[] }).__speech,
    );
    expect(spoken.at(-1)?.endsWith(`Think about this: ${question}`)).toBe(true);
});
