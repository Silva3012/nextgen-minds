import { expect, test } from "@playwright/test";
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

test("a parent confirms finished work and the child's levels and badges show on Home", async ({
    page,
}) => {
    const email = uniqueEmail("s42");
    let total = 0;
    const finish = page.getByRole("button", { name: "Finish mission" });
    const checkLink = page
        .getByRole("navigation", { name: "Parent" })
        .getByRole("link", { name: /^Check work/ });

    await test.step("a child with an approved project starts the missions", async () => {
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
        const header = page.getByText(/· Mission 1 of \d+$/);
        await expect(header).toBeVisible();
        total = Number(
            /of (\d+)$/.exec((await header.innerText()).trim())?.[1],
        );
        expect(total).toBeGreaterThan(4);
    });

    await test.step("with nothing finished, Home shows Spark everywhere and no badge", async () => {
        await page.goto("/");
        const pillars = page.getByRole("region", { name: "My four pillars" });
        await expect(pillars.getByText("Spark")).toHaveCount(4);
        await expect(
            page.getByText("Finish a mission to get your first badge."),
        ).toBeVisible();
        await page.getByRole("link", { name: "Continue mission" }).click();
    });

    await test.step("the first finished mission earns the First mission badge", async () => {
        await addPhoto(page);
        await finish.click();
        await expect(page.getByText(/· Mission 2 of \d+$/)).toBeVisible();
        await page.getByRole("link", { name: "Save and exit" }).click();
        await expect(page).toHaveURL(/\/$/);
        const pillars = page.getByRole("region", { name: "My four pillars" });
        for (const name of ["Create", "Discover", "Engineer", "Build"]) {
            await expect(
                pillars.getByText(name, { exact: true }),
            ).toBeVisible();
        }
        // Finished but not confirmed yet: still Spark.
        await expect(pillars.getByText("Spark")).toHaveCount(4);
        const badges = page.getByRole("region", { name: "My badges" });
        await expect(badges.getByText("First mission")).toBeVisible();
        await page.getByRole("link", { name: "Continue mission" }).click();
    });

    await test.step("the child finishes the rest, including the Show mission", async () => {
        for (let n = 2; n <= total; n++) {
            await expect(
                page.getByText(new RegExp(`· Mission ${n} of ${total}$`)),
            ).toBeVisible();
            await addPhoto(page);
            await finish.click();
        }
        await expect(page.getByText(/^You finished .+!$/)).toBeVisible();
        await page.getByRole("link", { name: "Back home" }).click();
        const badges = page.getByRole("region", { name: "My badges" });
        await expect(badges.getByText("First mission")).toBeVisible();
        await expect(badges.getByRole("listitem")).toHaveCount(2);
    });

    await test.step("the parent sees every pillar mission to check, and no Show mission", async () => {
        await parentLogsIn(page, email);
        await checkLink.click();
        await expect(page).toHaveURL(/\/parent\/check-work$/);
        const cards = page.getByRole("article");
        // total missions = pillar missions + one Show mission.
        await expect(cards).toHaveCount(total - 1);
        await expect(
            page.getByRole("heading", { name: /^Check work/ }),
        ).toContainText(`${total - 1} to check`);
        await expect(checkLink).toContainText(`${total - 1} to check`);
        await expect(
            cards.filter({ hasText: childName }).first(),
        ).toBeVisible();
        await expect(cards.getByText("Show", { exact: true })).toHaveCount(0);
        const first = cards.first();
        await expect(
            first.getByRole("img", { name: /^Photo of / }),
        ).toBeVisible();
    });

    await test.step("Confirm is a big button, leaves the list and drops the count", async () => {
        const confirm = page.getByRole("button", { name: "Confirm" }).first();
        const box = await confirm.boundingBox();
        expect(box?.height ?? 0).toBeGreaterThan(43);
        expect(box?.width ?? 0).toBeGreaterThan(43);
        await confirm.click();
        await expect(page.getByRole("article")).toHaveCount(total - 2);
        await expect(checkLink).toContainText(`${total - 2} to check`);
    });

    await test.step("the parent sees the child's levels on My children", async () => {
        await page.getByRole("link", { name: "My children" }).click();
        await expect(
            page.getByText(/Create .* · Discover .* · Engineer .* · Build /),
        ).toBeVisible();
    });

    await test.step("confirming the rest empties the list and the count goes", async () => {
        await checkLink.click();
        for (let left = total - 2; left > 0; left--) {
            await page.getByRole("button", { name: "Confirm" }).first().click();
            await expect(page.getByRole("article")).toHaveCount(left - 1);
        }
        await expect(
            page.getByText("Nothing to check right now."),
        ).toBeVisible();
        await expect(checkLink).not.toContainText("to check");
    });

    await test.step("the child's Home now shows the Quest stamp and all four pillar levels", async () => {
        await childLogsIn(page, childName);
        const badges = page.getByRole("region", { name: "My badges" });
        await expect(badges.getByText("Quest stamp")).toBeVisible();
        const pillars = page.getByRole("region", { name: "My four pillars" });
        for (const pillar of ["Create", "Discover", "Engineer", "Build"])
            await expect(
                pillars.getByText(pillar, { exact: true }),
            ).toBeVisible();
    });
});
