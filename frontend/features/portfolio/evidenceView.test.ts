import { describe, expect, it } from "vitest";
import {
    canAddMore,
    clockText,
    hasEvidence,
    itemLabel,
    reflectionFallback,
    reflectionMessage,
    type EvidenceItem,
} from "./evidenceView";
import { toEvidenceProblem } from "./evidenceProblems";
import { pickRecorderType } from "./recorderTypes";
import { plainType } from "./api/uploadEvidence";

function item(id: string, kind: EvidenceItem["kind"]): EvidenceItem {
    return {
        evidenceId: id,
        kind,
        contentType: kind === "Photo" ? "image/jpeg" : "audio/webm",
        url: `https://blob.test/${id}`,
        createdAt: "2026-12-14T10:00:00Z",
    };
}

describe("evidence helpers", () => {
    it("hasEvidence is false for nothing and true for one item", () => {
        expect(hasEvidence(undefined)).toBe(false);
        expect(hasEvidence([])).toBe(false);
        expect(hasEvidence([item("a", "Audio")])).toBe(true);
    });

    it("allows three photos and two voice notes", () => {
        const photos = [item("a", "Photo"), item("b", "Photo")];
        expect(canAddMore(photos, "Photo")).toBe(true);
        expect(canAddMore([...photos, item("c", "Photo")], "Photo")).toBe(
            false,
        );
        const notes = [item("d", "Audio"), item("e", "Audio")];
        expect(canAddMore(notes, "Audio")).toBe(false);
        expect(canAddMore(notes, "Photo")).toBe(true);
    });

    it("labels items by their place among their own kind", () => {
        const second = item("b", "Audio");
        const third = item("c", "Photo");
        const items = [item("a", "Photo"), second, third];
        expect(itemLabel(items, third)).toBe("Photo 2");
        expect(itemLabel(items, second)).toBe("Voice note 1");
    });

    it("formats the recorder clock", () => {
        expect(clockText(7)).toBe("0:07");
        expect(clockText(60)).toBe("1:00");
        expect(clockText(-3)).toBe("0:00");
    });

    it("shows one message for digits, emails and links", () => {
        expect(reflectionMessage("reflection_personal_details")).toContain(
            "numbers, emails and links",
        );
        expect(reflectionMessage("reflection_too_long")).toContain("280");
        expect(reflectionMessage("something_else")).toBe(reflectionFallback);
        expect(reflectionMessage(undefined)).toBe(reflectionFallback);
    });
});

describe("evidence problems", () => {
    it("offers a retry for upload_invalid only", () => {
        expect(toEvidenceProblem(400, { code: "upload_invalid" }).retry).toBe(
            true,
        );
        expect(
            toEvidenceProblem(409, { code: "evidence_limit" }),
        ).toMatchObject({
            kind: "limit",
            retry: false,
        });
        expect(toEvidenceProblem(409, { code: "mission_not_open" }).kind).toBe(
            "not_open",
        );
    });

    it("treats 401 as signed out and anything else as unknown", () => {
        expect(toEvidenceProblem(401, undefined).kind).toBe("signed_out");
        expect(toEvidenceProblem(500, {}).kind).toBe("unknown");
    });
});

describe("recorder types", () => {
    it("picks the first supported type", () => {
        expect(pickRecorderType((t) => t === "audio/mp4")).toBe("audio/mp4");
        expect(pickRecorderType(() => true)).toBe("audio/webm;codecs=opus");
        expect(pickRecorderType(() => false)).toBeUndefined();
    });

    it("sends the plain type without codecs", () => {
        expect(plainType("audio/webm;codecs=opus")).toBe("audio/webm");
        expect(plainType("Audio/MP4")).toBe("audio/mp4");
    });
});
