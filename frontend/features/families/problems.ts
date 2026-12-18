export type SignUpField = "name" | "email" | "password" | "consent";

export type SignUpErrors = {
    fields: Partial<Record<SignUpField, string>>;
    /** True when the email is already used: the form offers a sign-in link. */
    emailTaken: boolean;
    /** A message that belongs to the whole form, not one field. */
    form?: string;
};

export type SignInError =
    "invalid_credentials" | "locked_out" | "too_many_requests" | "unknown";

/** Shown when the API says "too many requests" (HTTP 429, code too_many_requests). Not the PIN lockout. */
export const slowDownMessage = "Slow down a little and try again in a minute.";

/** True for the rate-limit refusal, which is different from a lockout (423) or a daily limit. */
export function isTooManyRequests(status: number, body: unknown): boolean {
    return status === 429 && problemCode(body) === "too_many_requests";
}

const signUpFields: readonly SignUpField[] = [
    "name",
    "email",
    "password",
    "consent",
];

function isRecord(value: unknown): value is Record<string, unknown> {
    return typeof value === "object" && value !== null;
}

/** Reads the `code` extension from a ProblemDetails body of unknown shape. */
export function problemCode(body: unknown): string | undefined {
    return isRecord(body) && typeof body.code === "string"
        ? body.code
        : undefined;
}

/** Reads one coded field error (`fieldCodes.<field>`, matched ignoring case) from a ProblemDetails body of unknown shape. */
export function fieldCode(body: unknown, field: string): string | undefined {
    if (!isRecord(body) || !isRecord(body.fieldCodes)) return undefined;
    const wanted = field.toLowerCase();
    for (const [key, value] of Object.entries(body.fieldCodes))
        if (key.toLowerCase() === wanted && typeof value === "string")
            return value;
    return undefined;
}

/** Why an adult-only endpoint refused: a child is logged in, or the browser is in kid mode. */
export type AdultLock = "child-session" | "kid-mode";

/** Maps a failed adult-only response to the lock that caused it, if any. */
export function toAdultLock(
    status: number,
    body: unknown,
): AdultLock | undefined {
    if (status !== 403) return undefined;
    const code = problemCode(body);
    if (code === "child_session_active") return "child-session";
    if (code === "kid_mode_on") return "kid-mode";
    return undefined;
}

function firstMessage(value: unknown): string | undefined {
    return Array.isArray(value) && typeof value[0] === "string"
        ? value[0]
        : undefined;
}

/** Turns a failed sign-up response into messages the form can show. */
export function toSignUpErrors(status: number, body: unknown): SignUpErrors {
    if (isTooManyRequests(status, body))
        return { fields: {}, emailTaken: false, form: slowDownMessage };
    if (status === 409 && problemCode(body) === "email_taken") {
        return {
            fields: { email: "There is already an account with this email." },
            emailTaken: true,
        };
    }

    const fields: SignUpErrors["fields"] = {};
    if (status === 400 && isRecord(body) && isRecord(body.errors)) {
        const errors = body.errors;
        for (const [key, value] of Object.entries(errors)) {
            const field = signUpFields.find((f) => f === key.toLowerCase());
            const message = firstMessage(value);
            if (field && message) fields[field] = message;
        }
    }

    if (Object.keys(fields).length > 0) return { fields, emailTaken: false };
    return {
        fields,
        emailTaken: false,
        form: "Something went wrong. Please try again.",
    };
}

/** Turns a failed sign-in response into a kind the form can show. */
export function toSignInError(status: number, body: unknown): SignInError {
    const code = problemCode(body);
    if (isTooManyRequests(status, body)) return "too_many_requests";
    if (status === 423 || code === "locked_out") return "locked_out";
    if (status === 401 || code === "invalid_credentials")
        return "invalid_credentials";
    return "unknown";
}

export const signInMessages: Record<SignInError, string> = {
    invalid_credentials: "That email or password is not right. Try again.",
    locked_out: "Too many tries. Please wait 15 minutes, then try again.",
    too_many_requests: slowDownMessage,
    unknown: "Something went wrong. Please try again.",
};
