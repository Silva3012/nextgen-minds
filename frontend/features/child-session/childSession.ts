import {
    isTooManyRequests,
    problemCode,
    slowDownMessage,
} from "@/features/families/problems";

export type ChildLoginError =
    | { kind: "wrong_pin"; attemptsLeft: number | undefined }
    | { kind: "pin_locked" }
    | { kind: "too_many_requests" }
    | { kind: "child_not_found" }
    | { kind: "signed_out" }
    | { kind: "unknown" };

function attemptsLeftOf(body: unknown): number | undefined {
    if (typeof body !== "object" || body === null) return undefined;
    const value = (body as Record<string, unknown>).attemptsLeft;
    return typeof value === "number" && Number.isInteger(value) && value >= 0
        ? value
        : undefined;
}

/** Turns a failed child-login response into a kind the screen can show. */
export function toChildLoginError(
    status: number,
    body: unknown,
): ChildLoginError {
    const code = problemCode(body);
    if (isTooManyRequests(status, body)) return { kind: "too_many_requests" };
    if (status === 423 || code === "pin_locked") return { kind: "pin_locked" };
    if (code === "wrong_pin")
        return { kind: "wrong_pin", attemptsLeft: attemptsLeftOf(body) };
    if (status === 404 || code === "child_not_found")
        return { kind: "child_not_found" };
    if (status === 401) return { kind: "signed_out" };
    return { kind: "unknown" };
}

/** Child-facing text: short and plain. */
export function childLoginMessage(error: ChildLoginError): string {
    switch (error.kind) {
        case "wrong_pin":
            if (error.attemptsLeft === undefined)
                return "That PIN is not right. Try again.";
            return `That PIN is not right. ${error.attemptsLeft} ${error.attemptsLeft === 1 ? "try" : "tries"} left.`;
        case "pin_locked":
            return "Too many tries. Take a break and try again in 10 minutes.";
        case "too_many_requests":
            return slowDownMessage;
        case "child_not_found":
            return "We can't find that builder. Ask a grown-up to check.";
        case "signed_out":
            return "A grown-up needs to sign in first.";
        case "unknown":
            return "Something went wrong. Please try again.";
    }
}
