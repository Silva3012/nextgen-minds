import {
    fieldCode,
    isTooManyRequests,
    problemCode,
    slowDownMessage,
} from "@/features/families/problems";

/** The word a parent must type. Exact and case-sensitive (the server trims spaces). */
export const CONFIRMATION_WORD = "DELETE";

export type DeleteField = "password" | "confirmation";

export type DeleteErrors = {
    fields: Partial<Record<DeleteField, string>>;
    /** A message for the whole form. */
    form?: string;
};

export const deleteFieldMessages: Record<string, string> = {
    password_incorrect: "That password is not right. Try again.",
    confirmation_mismatch: `Type the word ${CONFIRMATION_WORD} in capital letters.`,
};

export const lockedOutMessage =
    "Too many wrong passwords. Please wait 15 minutes, then try again.";
export const genericDeleteMessage =
    "We could not delete your family. Nothing was lost. Please try again.";

/** Both fields must have something in them before the button works. */
export function canDelete(password: string, confirmation: string): boolean {
    return password.length > 0 && confirmation.trim().length > 0;
}

/** Turns a failed delete response into messages the form can show. */
export function toDeleteErrors(status: number, body: unknown): DeleteErrors {
    if (isTooManyRequests(status, body))
        return { fields: {}, form: slowDownMessage };
    if (status === 423 || problemCode(body) === "locked_out")
        return { fields: {}, form: lockedOutMessage };
    if (status === 401)
        return { fields: {}, form: "Please sign in again, then try again." };
    if (status === 403)
        return {
            fields: {},
            form: "Only a grown-up who is signed in can delete a family.",
        };

    if (status === 400) {
        const fields: DeleteErrors["fields"] = {};
        const password = deleteFieldMessages[fieldCode(body, "password") ?? ""];
        const confirmation =
            deleteFieldMessages[fieldCode(body, "confirmation") ?? ""];
        if (password) fields.password = password;
        if (confirmation) fields.confirmation = confirmation;
        if (password || confirmation) return { fields };
    }
    return { fields: {}, form: genericDeleteMessage };
}
