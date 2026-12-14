import { expect, test, type Page } from "@playwright/test";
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

/** Replaces speechSynthesis with a recorder so Listen can be checked without audio. */
async function stubSpeech(page: Page) {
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
                speak: (u: { text: string }) => calls.push(`speak:${u.text}`),
                cancel: () => calls.push("cancel"),
            },
        });
    });
}

test("the player: double tap, reload after finishing, bad id, 44 px targets and read-aloud", async ({
    page,
}) => {
    const email = uniqueEmail("s31x");
    let projectUrl = "";
    let playerUrl = "";
    let total = 0;

    await stubSpeech(page);

    await test.step("a project is made, sent and approved", async () => {
        await signUpAndLogInChild(page, email, childName);
        await fillNewProject(page);
        await generateNewProject(page);
        await expect(page).toHaveURL(/\/projects\/[0-9a-f-]{36}$/);
        projectUrl = page.url();
        await page.getByRole("button", { name: "Send to my parent" }).click();
        await expect(
            page.getByText("Sent! Your parent will check it."),
        ).toBeVisible();
        await parentApprovesFirst(page, email);
        await childLogsIn(page, childName);
        await page.goto(projectUrl);
        await page.getByRole("button", { name: "Start missions" }).click();
        await expect(page).toHaveURL(/\/missions\/[0-9a-f-]{36}$/);
        playerUrl = page.url();
        const header = page.getByText(/· Mission 1 of \d+$/);
        await expect(header).toBeVisible();
        total = Number((await header.innerText()).match(/of (\d+)/)?.[1]);
    });

    await test.step("every button and link is at least 44 px at 390 px wide", async () => {
        const targets = page.getByRole("button").or(page.getByRole("link"));
        const count = await targets.count();
        expect(count).toBeGreaterThan(2);
        for (let i = 0; i < count; i++) {
            const el = targets.nth(i);
            if (!(await el.isVisible())) continue;
            const box = await el.boundingBox();
            const name = await el.innerText();
            expect(
                box?.height ?? 0,
                `height of "${name}"`,
            ).toBeGreaterThanOrEqual(43.5);
        }
    });

    await test.step("Listen reads, stops and restarts", async () => {
        const read = () =>
            page.evaluate(
                () => (window as unknown as { __speech: string[] }).__speech,
            );
        await page.getByRole("button", { name: "Listen to the steps" }).click();
        let calls = await read();
        expect(calls.at(-1)).toMatch(/^speak:.+/);
        await page.getByRole("button", { name: "Stop listening" }).click();
        calls = await read();
        expect(calls.at(-1)).toBe("cancel");
        await expect(
            page.getByRole("button", { name: "Listen to the steps" }),
        ).toBeVisible();
        await page.getByRole("button", { name: "Listen to the steps" }).click();
        calls = await read();
        expect(calls.filter((c) => c.startsWith("speak:"))).toHaveLength(2);
        // Moving to the next mission stops the speech.
        await addPhoto(page);
        await page.getByRole("button", { name: "Finish mission" }).click();
        await expect(page.getByText(/· Mission 2 of \d+$/)).toBeVisible();
        await expect(
            page.getByRole("button", { name: "Listen to the steps" }),
        ).toBeVisible();
        expect((await read()).at(-1)).toBe("cancel");
    });

    await test.step("a double tap on Finish mission finishes only one mission", async () => {
        // A second request for the same mission is allowed (the server repeats safely);
        // finishing a different mission is not.
        const completed = new Set<string>();
        const settled: Promise<unknown>[] = [];
        page.on("request", (r) => {
            if (r.method() === "POST" && r.url().endsWith("/complete")) {
                completed.add(r.url());
                settled.push(r.response());
            }
        });
        await addPhoto(page);
        await page.getByRole("button", { name: "Finish mission" }).dblclick();
        await expect(page.getByText(/· Mission 3 of \d+$/)).toBeVisible();
        await Promise.all(settled);
        expect(completed.size).toBe(1);
        await expect(page.getByText(/· Mission 3 of \d+$/)).toBeVisible();
    });

    await test.step("finishing all, then reloading, still shows the finished screen", async () => {
        for (let n = 3; n <= total; n++) {
            await expect(
                page.getByText(new RegExp(`· Mission ${n} of ${total}$`)),
            ).toBeVisible();
            await addPhoto(page);
            await page.getByRole("button", { name: "Finish mission" }).click();
        }
        await expect(page.getByText(/^You finished .+!$/)).toBeVisible();
        await page.reload();
        await expect(page.getByText(/^You finished .+!$/)).toBeVisible();
        await expect(
            page.getByRole("link", { name: "Back home" }),
        ).toBeVisible();
        await expect(
            page.getByRole("button", { name: "Finish mission" }),
        ).toHaveCount(0);
    });

    await test.step("a bad id says it can't find the project", async () => {
        await page.goto("/missions/00000000-0000-0000-0000-000000000000");
        await expect(
            page.getByText("We can't find that project"),
        ).toBeVisible();
        await page.goto("/missions/not-a-guid");
        await expect(
            page.getByText("We can't find that project"),
        ).toBeVisible();
        await page.goto(playerUrl);
        await expect(page.getByText(/^You finished .+!$/)).toBeVisible();
    });
});

test("Listen is hidden when the browser has no speech", async ({ page }) => {
    await page.addInitScript(() => {
        Reflect.deleteProperty(window, "speechSynthesis");
        Reflect.deleteProperty(window, "SpeechSynthesisUtterance");
    });
    const email = uniqueEmail("s31n");
    await signUpAndLogInChild(page, email, childName);
    await fillNewProject(page);
    await generateNewProject(page);
    await page.getByRole("button", { name: "Send to my parent" }).click();
    await expect(
        page.getByText("Sent! Your parent will check it."),
    ).toBeVisible();
    const projectUrl = page.url();
    await parentApprovesFirst(page, email);
    await childLogsIn(page, childName);
    await page.goto(projectUrl);
    await page.getByRole("button", { name: "Start missions" }).click();
    await expect(page.getByRole("list", { name: "Steps" })).toBeVisible();
    expect(await page.evaluate(() => "speechSynthesis" in window)).toBe(false);
    await expect(
        page.getByRole("button", { name: /Listen to the steps/ }),
    ).toHaveCount(0);
});
