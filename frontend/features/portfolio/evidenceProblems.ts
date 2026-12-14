import { problemCode } from "@/features/families/problems";

export type EvidenceProblemKind =
    "limit" | "not_open" | "required" | "invalid" | "signed_out" | "unknown";

export type EvidenceProblem = {
    kind: EvidenceProblemKind;
    message: string;
    /** Trying the same thing again may work. */
    retry: boolean;
};

const unknownMessage = "Something went wrong. Please try again.";

const problems: Record<string, EvidenceProblem> = {
    evidence_limit: {
        kind: "limit",
        message: "That is the most you can add. Remove one first.",
        retry: false,
    },
    mission_not_open: {
        kind: "not_open",
        message: "You can add this when you get to this mission.",
        retry: false,
    },
    evidence_required: {
        kind: "required",
        message: "Add another photo or voice note before you remove this one.",
        retry: false,
    },
    upload_invalid: {
        kind: "invalid",
        message: "That did not work. Please try again.",
        retry: true,
    },
};

export const unknownProblem: EvidenceProblem = {
    kind: "unknown",
    message: unknownMessage,
    retry: true,
};

/** Turns a failed evidence response into a kind message and says whether a retry makes sense. */
export function toEvidenceProblem(
    status: number,
    body: unknown,
): EvidenceProblem {
    if (status === 401)
        return {
            kind: "signed_out",
            message: "Let's log you in again.",
            retry: false,
        };
    const code = problemCode(body);
    return (code ? problems[code] : undefined) ?? unknownProblem;
}

/** Thrown by the evidence calls so a mutation can show the right message. */
export class EvidenceError extends Error {
    constructor(
        readonly problem: EvidenceProblem,
        /** The HTTP status when the API answered, so callers can tell a refusal from a lost answer. */
        readonly status?: number,
    ) {
        super(problem.message);
    }
}

export function problemOf(error: unknown): EvidenceProblem {
    return error instanceof EvidenceError ? error.problem : unknownProblem;
}
