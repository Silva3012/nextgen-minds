import { expect, test } from "@playwright/test";
import {
    addPhoto,
    childLogsIn,
    fillNewProject,
    generateNewProject,
    parentApprovesFirst,
    signUpAndLogInChild,
    uniqueEmail,
} from "./helpers";

// A fake microphone and no permission prompt, for the voice note step only.
test.use({
    launchOptions: {
        executablePath: process.env.PW_CHROMIUM_PATH || undefined,
        args: [
            "--use-fake-device-for-media-stream",
            "--use-fake-ui-for-media-stream",
        ],
    },
    permissions: ["microphone"],
});

const childName = "Lerato";

test("a child adds a photo, a voice note and a reflection, then finishes the mission", async ({
    page,
}) => {
    const email = uniqueEmail("s32");
    const finish = page.getByRole("button", { name: "Finish mission" });
    const thumbnails = page.getByRole("img", { name: /^Photo \d$/ });

    await test.step("a child gets a project and starts the missions", async () => {
        await signUpAndLogInChild(page, email, childName);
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
        await expect(page.getByText(/· Mission 1 of \d+$/)).toBeVisible();
    });

    await test.step("Finish is blocked and says why until there is evidence", async () => {
        await expect(finish).toBeDisabled();
        await expect(
            page.getByText("Add a photo or voice note first."),
        ).toBeVisible();
        await expect(
            page.getByText("Photo of your work, not you."),
        ).toBeVisible();
        const add = page.getByRole("button", { name: "Add a photo" });
        expect((await add.boundingBox())?.height ?? 0).toBeGreaterThan(43);
    });

    await test.step("a photo shows as a thumbnail, can be removed and added again", async () => {
        await addPhoto(page);
        await expect(thumbnails).toHaveCount(1);
        await expect(finish).toBeEnabled();
        await page.getByRole("button", { name: "Remove photo 1" }).click();
        await expect(thumbnails).toHaveCount(0);
        await expect(finish).toBeDisabled();
        await addPhoto(page);
        await expect(thumbnails).toHaveCount(1);
        await expect(finish).toBeEnabled();
    });

    await test.step("the photo goes straight to storage and is a small JPEG", async () => {
        const src = await thumbnails.first().getAttribute("src");
        expect(src).toContain("sig=");
        const bytes = await page.evaluate(async (url) => {
            // The <img> already cached this photo without CORS (links are cacheable now), and a
            // CORS fetch must not reuse that copy, so skip the cache. The app itself never fetches
            // read links; it only shows them in <img> and <audio>.
            const res = await fetch(url as string, { cache: "no-store" });
            const blob = await res.blob();
            const bitmap = await createImageBitmap(blob);
            return {
                type: blob.type,
                size: blob.size,
                longSide: Math.max(bitmap.width, bitmap.height),
            };
        }, src);
        expect(bytes.type).toBe("image/jpeg");
        expect(bytes.size).toBeLessThan(2 * 1024 * 1024);
        expect(bytes.longSide).toBeLessThanOrEqual(1600);
    });

    await test.step("a voice note is recorded, played back and kept", async () => {
        await page.getByRole("button", { name: "Voice note" }).click();
        await expect(page.getByRole("timer")).toBeVisible();
        await expect(page.getByRole("timer")).toContainText("0:01");
        await page.getByRole("button", { name: "Stop" }).click();
        await expect(page.getByLabel("Your voice note")).toBeVisible();
        await page.getByRole("button", { name: "Keep", exact: true }).click();
        await expect(
            page.getByLabel("Voice note 1", { exact: true }),
        ).toBeVisible();
    });

    await test.step("a reflection with digits gets a friendly message, a good one saves", async () => {
        const box = page.getByLabel("What surprised you?");
        const save = page.getByRole("button", { name: "Save", exact: true });
        await box.fill("Call me on 0821234567");
        await save.click();
        await expect(
            page.getByText(/leave out numbers, emails and links/),
        ).toBeVisible();
        await box.fill("The paper folded the other way than I thought.");
        await save.click();
        await expect(page.getByText("Saved.")).toBeVisible();
        await page.reload();
        await expect(page.getByLabel("What surprised you?")).toHaveValue(
            "The paper folded the other way than I thought.",
        );
        await expect(thumbnails).toHaveCount(1);
    });

    await test.step("the mission can be finished", async () => {
        await finish.click();
        await expect(page.getByText(/· Mission 2 of \d+$/)).toBeVisible();
        await expect(page.getByLabel("What surprised you?")).toHaveValue("");
        await expect(finish).toBeDisabled();
    });
});
