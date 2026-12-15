import type { components } from "@/lib/api/schema";

type RatableProjectDto = components["schemas"]["RatableProject"];

export const commentMaxLength = 280;
export const starValues = [1, 2, 3, 4, 5] as const;
export type Stars = (typeof starValues)[number];

export type RatableProject = {
    questId: string;
    childName: string;
    questTitle: string;
    finishedAt: string;
    stars: Stars | null;
    comment: string | null;
};

function toStars(value: number | string | null): Stars | null {
    const n = Number(value);
    return starValues.find((s) => s === n) ?? null;
}

/** Normalises the API shape (int32 may arrive typed as number or string). */
export function toRatableProject(dto: RatableProjectDto): RatableProject {
    return { ...dto, stars: toStars(dto.stars) };
}

export function starLabel(stars: number): string {
    return stars === 1 ? "1 star" : `${stars} stars`;
}

/** "You gave Juice Lab 4 stars" */
export function ratedText(title: string, stars: number): string {
    return `You gave ${title} ${starLabel(stars)}`;
}

export function finishedText(isoDate: string): string {
    const date = new Date(isoDate);
    if (Number.isNaN(date.getTime())) return "";
    return `Finished ${date.toLocaleDateString("en-ZA", {
        day: "numeric",
        month: "long",
        year: "numeric",
    })}`;
}

export function counterText(comment: string): string {
    return `${comment.length} / ${commentMaxLength}`;
}

export type RatingField = "stars" | "comment";
export type RatingFieldErrors = Partial<Record<RatingField, string>>;

const codeMessages: Record<string, string> = {
    stars_out_of_range: "Please choose between 1 and 5 stars.",
    comment_too_long: `Please keep your comment to ${commentMaxLength} characters or fewer.`,
    comment_contact_details: "Please leave out email addresses and links.",
    comment_not_allowed:
        "Please change your comment. It has a word we can't accept.",
};

const fallbackMessage: Record<RatingField, string> = {
    stars: "Please choose between 1 and 5 stars.",
    comment: "Please check your comment and try again.",
};

/** Plain message for a field's error code (unknown codes get a general message). */
export function messageForCode(
    field: RatingField,
    code: string | undefined,
): string | undefined {
    if (code === undefined) return undefined;
    return codeMessages[code] ?? fallbackMessage[field];
}

export type SaveOutcome =
    | { kind: "saved" }
    | { kind: "invalid"; errors: RatingFieldErrors }
    | { kind: "stale" }
    | { kind: "locked" }
    | { kind: "signed_out" }
    | { kind: "unknown" };

/** Maps a save response; 404 and 409 mean the list is out of date. */
export function toSaveOutcome(
    status: number,
    lockedByAdultGate: boolean,
    errors: RatingFieldErrors,
): SaveOutcome {
    if (status >= 200 && status < 300) return { kind: "saved" };
    if (status === 400)
        return Object.keys(errors).length > 0
            ? { kind: "invalid", errors }
            : { kind: "unknown" };
    if (status === 404 || status === 409) return { kind: "stale" };
    if (status === 401) return { kind: "signed_out" };
    if (status === 403 && lockedByAdultGate) return { kind: "locked" };
    return { kind: "unknown" };
}

export const staleNote =
    "That project could not be rated, so we refreshed the list.";
export const unknownNote = "Something went wrong. Please try again.";

/** The comment to send: trimmed, or null when blank. */
export function commentToSend(comment: string): string | null {
    const trimmed = comment.trim();
    return trimmed === "" ? null : trimmed;
}
