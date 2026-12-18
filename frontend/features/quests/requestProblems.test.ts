import { describe, expect, it } from "vitest";
import { toQuestRequestError } from "./requestProblems";

describe("toQuestRequestError", () => {
    it("maps a blocked noticed text to kind copy", () => {
        const error = toQuestRequestError(400, {
            errors: { noticed: ["x"] },
            fieldCodes: { noticed: "noticed_not_allowed" },
        });
        expect(error).toEqual({
            kind: "fields",
            fields: {
                noticed:
                    "Let's pick something safer to build. Try different words.",
            },
        });
    });

    it("puts sessions and minutes errors on the time field", () => {
        const error = toQuestRequestError(400, {
            fieldCodes: { minutesPerSession: "minutes_out_of_range" },
        });
        expect(error).toMatchObject({
            kind: "fields",
            fields: { time: expect.stringContaining("15 and 90") },
        });
    });

    it("uses a generic sentence for a code it does not know", () => {
        const error = toQuestRequestError(400, {
            fieldCodes: { interests: "something_new" },
        });
        expect(error).toMatchObject({
            kind: "fields",
            fields: { interests: "Something went wrong. Please try again." },
        });
    });

    it("shows the 429 title", () => {
        expect(
            toQuestRequestError(429, {
                code: "daily_limit_reached",
                title: "That's all for today!",
            }),
        ).toEqual({ kind: "limit", message: "That's all for today!" });
    });

    it("falls back to a kind limit sentence without a title", () => {
        expect(
            toQuestRequestError(429, { code: "monthly_cap_reached" }),
        ).toMatchObject({ kind: "limit" });
    });

    it("knows a signed-out child and unknown failures", () => {
        expect(toQuestRequestError(401, undefined)).toEqual({
            kind: "signed_out",
        });
        expect(toQuestRequestError(500, undefined)).toEqual({
            kind: "unknown",
        });
        expect(toQuestRequestError(400, {})).toEqual({ kind: "unknown" });
    });
});

describe("429 limits", () => {
    const daily = "That's all the new projects for today. Come back tomorrow!";
    it.each(["daily_limit_reached", "family_daily_limit_reached"])(
        "shows the come-back-tomorrow text (no title) for %s",
        (code) => {
            expect(toQuestRequestError(429, { code })).toEqual({
                kind: "limit",
                message: daily,
            });
        },
    );
    it("shows the slow-down text for too_many_requests", () => {
        expect(toQuestRequestError(429, { code: "too_many_requests" })).toEqual(
            {
                kind: "limit",
                message: "Slow down a little and try again in a minute.",
            },
        );
    });
    it("never shows raw JSON when the body is not a problem", () => {
        expect(toQuestRequestError(429, "<html>")).toEqual({
            kind: "limit",
            message: daily,
        });
    });
});
