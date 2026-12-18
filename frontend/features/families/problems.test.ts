import { describe, expect, it } from "vitest";
import {
    fieldCode,
    signInMessages,
    slowDownMessage,
    problemCode,
    toAdultLock,
    toSignInError,
    toSignUpErrors,
} from "./problems";

describe("problemCode", () => {
    it("reads the code extension", () => {
        expect(problemCode({ code: "email_taken" })).toBe("email_taken");
    });

    it.each([null, undefined, "x", 4, {}, { code: 1 }])(
        "returns undefined for %j",
        (body) => {
            expect(problemCode(body)).toBeUndefined();
        },
    );
});

describe("fieldCode", () => {
    it("reads a field's code, ignoring the case of the key", () => {
        expect(fieldCode({ fieldCodes: { Pin: "pin_too_easy" } }, "pin")).toBe(
            "pin_too_easy",
        );
    });

    it.each([
        null,
        "x",
        {},
        { fieldCodes: null },
        { fieldCodes: { pin: 1 } },
        { fieldCodes: { other: "a" } },
    ])("returns undefined for %j", (body) => {
        expect(fieldCode(body, "pin")).toBeUndefined();
    });
});

describe("toSignUpErrors", () => {
    it("maps validation errors to their fields, first message each", () => {
        const result = toSignUpErrors(400, {
            errors: {
                consent: ["Please tick the box.", "second"],
                Password: ["Use at least 10 characters."],
                other: ["ignored"],
            },
        });
        expect(result.fields).toEqual({
            consent: "Please tick the box.",
            password: "Use at least 10 characters.",
        });
        expect(result.emailTaken).toBe(false);
        expect(result.form).toBeUndefined();
    });

    it("marks a taken email on the email field", () => {
        const result = toSignUpErrors(409, { code: "email_taken" });
        expect(result.emailTaken).toBe(true);
        expect(result.fields.email).toBeDefined();
    });

    it("falls back to a form message for anything else", () => {
        expect(toSignUpErrors(500, null).form).toBeDefined();
        expect(
            toSignUpErrors(400, { errors: { x: ["y"] } }).form,
        ).toBeDefined();
        expect(toSignUpErrors(409, { code: "other" }).form).toBeDefined();
    });
});

describe("toSignInError", () => {
    it("maps 423 to locked_out", () => {
        expect(toSignInError(423, { code: "locked_out" })).toBe("locked_out");
    });

    it("maps a locked_out code even on 401", () => {
        expect(toSignInError(401, { code: "locked_out" })).toBe("locked_out");
    });

    it("maps 401 to invalid_credentials", () => {
        expect(toSignInError(401, { code: "invalid_credentials" })).toBe(
            "invalid_credentials",
        );
    });

    it("maps anything else to unknown", () => {
        expect(toSignInError(500, undefined)).toBe("unknown");
    });
});

describe("toAdultLock", () => {
    it("maps child_session_active on 403", () => {
        expect(toAdultLock(403, { code: "child_session_active" })).toBe(
            "child-session",
        );
    });

    it("maps kid_mode_on on 403", () => {
        expect(toAdultLock(403, { code: "kid_mode_on" })).toBe("kid-mode");
    });

    it("ignores other codes, other statuses and odd bodies", () => {
        expect(toAdultLock(403, { code: "other" })).toBeUndefined();
        expect(toAdultLock(403, undefined)).toBeUndefined();
        expect(toAdultLock(401, { code: "kid_mode_on" })).toBeUndefined();
    });
});

describe("too_many_requests", () => {
    const body = { code: "too_many_requests" };
    it("is a slow-down message on sign-in, apart from the lockout", () => {
        expect(toSignInError(429, body)).toBe("too_many_requests");
        expect(signInMessages.too_many_requests).toBe(slowDownMessage);
        expect(signInMessages.too_many_requests).not.toBe(
            signInMessages.locked_out,
        );
    });
    it("is a form message on sign-up", () => {
        expect(toSignUpErrors(429, body).form).toBe(slowDownMessage);
    });
});
