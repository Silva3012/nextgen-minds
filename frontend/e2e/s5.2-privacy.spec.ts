import { readFileSync } from "node:fs";
import { inflateRawSync } from "node:zlib";
import { expect, test, type Page } from "@playwright/test";
import {
    addPhoto,
    childLogsIn,
    fillNewProject,
    generateNewProject,
    parentApprovesFirst,
    password,
    signUpAndLogInChild,
    uniqueEmail,
} from "./helpers";

/**
 * S5.2: a parent downloads the family's data (a real ZIP, streamed by the real
 * API under Kestrel), then deletes the family and the old sign-in stops working.
 */

const childName = "Lerato";

type ZipEntry = { name: string; bytes: Buffer };

/** Reads a ZIP through its central directory (the API streams entries with data descriptors). */
function readZip(file: Buffer): ZipEntry[] {
    let eocd = file.length - 22;
    while (eocd >= 0 && file.readUInt32LE(eocd) !== 0x06054b50) eocd--;
    if (eocd < 0) throw new Error("Not a ZIP: no end-of-directory record.");
    const count = file.readUInt16LE(eocd + 10);
    let cursor = file.readUInt32LE(eocd + 16);
    const entries: ZipEntry[] = [];
    for (let i = 0; i < count; i++) {
        expect(file.readUInt32LE(cursor)).toBe(0x02014b50);
        const method = file.readUInt16LE(cursor + 10);
        const compressed = file.readUInt32LE(cursor + 20);
        const nameLength = file.readUInt16LE(cursor + 28);
        const extraLength = file.readUInt16LE(cursor + 30);
        const commentLength = file.readUInt16LE(cursor + 32);
        const localOffset = file.readUInt32LE(cursor + 42);
        const name = file.toString(
            "utf8",
            cursor + 46,
            cursor + 46 + nameLength,
        );
        const dataStart =
            localOffset +
            30 +
            file.readUInt16LE(localOffset + 26) +
            file.readUInt16LE(localOffset + 28);
        const raw = file.subarray(dataStart, dataStart + compressed);
        entries.push({
            name,
            bytes: method === 0 ? Buffer.from(raw) : inflateRawSync(raw),
        });
        cursor += 46 + nameLength + extraLength + commentLength;
    }
    return entries;
}

async function expectBigEnough(page: Page, name: string | RegExp) {
    const box = await page.getByRole("button", { name }).boundingBox();
    expect(box?.height ?? 0).toBeGreaterThan(43);
}

test("/privacy and /goodbye open with no session and show the D-031 facts", async ({
    page,
}) => {
    await page.goto("/privacy");
    await expect(
        page.getByRole("heading", { name: "Privacy notice", level: 1 }),
    ).toBeVisible();
    await expect(page.getByText("placeholder until it is ready")).toBeVisible();
    await expect(page.getByText("2026-12-draft")).toBeVisible();
    for (const heading of [
        "What we keep",
        "Download your data",
        "Delete your family",
        "What is kept after you delete",
    ]) {
        await expect(
            page.getByRole("heading", { name: heading, level: 2 }),
        ).toBeVisible();
    }
    await expect(page.getByText(/up to 30 days/)).toBeVisible();
    await expect(page.getByText(/up to 7 days/)).toBeVisible();
    await expect(
        page.getByText(/Anonymous records of what our AI/),
    ).toBeVisible();

    await page.goto("/goodbye");
    await expect(
        page.getByRole("heading", { name: "Your family is deleted" }),
    ).toBeVisible();
    await expect(page).toHaveURL(/\/goodbye$/);
});

test("a parent downloads the family ZIP, then deletes the family and the old sign-in fails", async ({
    page,
}) => {
    test.setTimeout(180_000);
    const email = uniqueEmail("s52");

    await test.step("a child has a project with a photo", async () => {
        await signUpAndLogInChild(page, email, childName);

        // A child session never gets Settings.
        await page.goto("/parent/settings");
        await expect(
            page.getByRole("heading", { name: "Download your family's data" }),
        ).toHaveCount(0);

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
        await addPhoto(page);
        await page.getByRole("button", { name: "Log out" }).click();
    });

    await test.step("the parent opens Settings from the nav, at phone width", async () => {
        await page.goto("/parent/approvals");
        await page.getByLabel("Email").fill(email);
        await page.getByLabel("Password").fill(password);
        await page.getByRole("button", { name: "Open parent area" }).click();
        await expect(page).toHaveURL(/\/parent\/approvals$/);
        await page.setViewportSize({ width: 360, height: 800 });
        await page
            .getByRole("navigation", { name: "Parent" })
            .getByRole("link", { name: "Settings" })
            .click();
        await expect(page).toHaveURL(/\/parent\/settings$/);
        await expectBigEnough(page, "Download my family's data");
        await expect(page.getByLabel("Your password")).toBeVisible();
        await expect(page.getByLabel(/^Type DELETE to confirm/)).toBeVisible();
        // No sideways scroll at 360 px.
        const overflow = await page.evaluate(
            () =>
                document.documentElement.scrollWidth -
                document.documentElement.clientWidth,
        );
        expect(overflow).toBeLessThanOrEqual(0);
    });

    await test.step("the download is a real ZIP with the family and the photo", async () => {
        const downloading = page.waitForEvent("download");
        await page
            .getByRole("button", { name: "Download my family's data" })
            .click();
        const download = await downloading;
        expect(download.suggestedFilename()).toMatch(
            /^nextgen-minds-family-\d{4}-\d{2}-\d{2}\.zip$/,
        );
        await expect(
            page.getByText("Your download has started."),
        ).toBeVisible();
        const path = await download.path();
        const entries = readZip(readFileSync(path));
        const names = entries.map((e) => e.name);
        expect(names).toContain("family.json");
        const photo = entries.find((e) =>
            /^evidence\/lerato\/[^/]+\/[^/]+-1\.jpg$/.test(e.name),
        );
        expect(photo, `entries were: ${names.join(", ")}`).toBeDefined();
        expect(photo?.bytes.subarray(0, 3)).toEqual(
            Buffer.from([0xff, 0xd8, 0xff]),
        );
        const json = entries
            .find((e) => e.name === "family.json")
            ?.bytes.toString("utf8");
        const family = JSON.parse(json ?? "{}") as Record<string, unknown>;
        expect(family.exportVersion).toBe(1);
        expect(family.missingFiles).toEqual([]);
        for (const secret of [
            "pinHash",
            "PinHash",
            "passwordHash",
            "lockout",
            "securityStamp",
            "sig=",
            "blob.core",
            "127.0.0.1:10000",
        ]) {
            expect(json).not.toContain(secret);
        }
        expect(json).toContain(email);
        expect(json).toContain(childName);
    });

    await test.step("delete stays off until both fields are filled, and says what is wrong", async () => {
        const remove = page.getByRole("button", {
            name: "Delete my family for good",
        });
        await expectBigEnough(page, "Delete my family for good");
        await expect(remove).toBeDisabled();
        await page.getByLabel("Your password").fill("not-the-password");
        await expect(remove).toBeDisabled();
        await page.getByLabel(/^Type DELETE to confirm/).fill("delete");
        await expect(remove).toBeEnabled();
        await remove.click();
        await expect(
            page.getByText("That password is not right. Try again."),
        ).toBeVisible();
        await expect(
            page.getByText("Type the word DELETE in capital letters."),
        ).toBeVisible();
        await expect(page).toHaveURL(/\/parent\/settings$/);
        // Nothing was deleted: the parent area still works.
        await page.reload();
        await expect(
            page.getByRole("heading", { name: "Delete your family" }),
        ).toBeVisible();
    });

    await test.step("the right password and DELETE end at the goodbye page", async () => {
        await page.getByLabel("Your password").fill(password);
        await page.getByLabel(/^Type DELETE to confirm/).fill("DELETE");
        await page
            .getByRole("button", { name: "Delete my family for good" })
            .click();
        await expect(page).toHaveURL(/\/goodbye$/);
        await expect(
            page.getByRole("heading", { name: "Your family is deleted" }),
        ).toBeVisible();
    });

    await test.step("Back does not show the old family, and the old sign-in fails", async () => {
        await page.goBack();
        await expect(
            page.getByRole("heading", { name: "Delete your family" }),
        ).toHaveCount(0);
        await expect(page.getByText(childName)).toHaveCount(0);

        await page.goto("/signin");
        await page.getByLabel("Email").fill(email);
        await page.getByLabel("Password").fill(password);
        await page.getByRole("button", { name: "Sign in" }).click();
        await expect(page).toHaveURL(/\/signin$/);
        await expect(page.getByRole("alert").first()).toBeVisible();
    });

    await test.step("the same email can sign up again", async () => {
        await page.goto("/signup");
        await page.getByLabel("Your name").fill("Nomsa Dlamini");
        await page.getByLabel("Email").fill(email);
        await page.getByLabel("Password").fill(password);
        await page.getByLabel(/I am this child's parent or guardian/).check();
        await page.getByRole("button", { name: "Create account" }).click();
        await expect(page).toHaveURL(/\/parent$/);
        await expect(page.getByText(childName)).toHaveCount(0);
    });
});

test("the download shows a kind message, not raw JSON, when told to slow down", async ({
    page,
}) => {
    await page.goto("/signup");
    await page.getByLabel("Your name").fill("Nomsa Dlamini");
    await page.getByLabel("Email").fill(uniqueEmail("s52"));
    await page.getByLabel("Password").fill(password);
    await page.getByLabel(/I am this child's parent or guardian/).check();
    await page.getByRole("button", { name: "Create account" }).click();
    await expect(page).toHaveURL(/\/parent$/);

    // Faked, so the real 3-per-10-minutes limit is never used up.
    await page.route("**/api/families/me/export", (route) =>
        route.fulfill({
            status: 429,
            headers: { "Retry-After": "600" },
            contentType: "application/problem+json",
            body: JSON.stringify({
                title: "Too many",
                status: 429,
                code: "too_many_requests",
            }),
        }),
    );
    await page.setViewportSize({ width: 1280, height: 800 });
    await page.goto("/parent/settings");
    await expectBigEnough(page, "Download my family's data");
    await expectBigEnough(page, "Delete my family for good");
    const overflow = await page.evaluate(
        () =>
            document.documentElement.scrollWidth -
            document.documentElement.clientWidth,
    );
    expect(overflow).toBeLessThanOrEqual(0);
    let downloaded = false;
    page.on("download", () => {
        downloaded = true;
    });
    await page
        .getByRole("button", { name: "Download my family's data" })
        .click();
    await expect(
        page.getByRole("alert").getByText(/try again in about 10 minutes/),
    ).toBeVisible();
    await expect(page.getByText("too_many_requests")).toHaveCount(0);
    expect(downloaded).toBe(false);
    await expect(page).toHaveURL(/\/parent\/settings$/);
});
