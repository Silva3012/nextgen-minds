import { describe, expect, it } from "vitest";
import {
    itemKey,
    noteForConfirm,
    photoAlt,
    splitEvidence,
    toCheckText,
    toConfirmOutcome,
    voiceNoteLabel,
    type CheckWorkItem,
} from "./checkWorkView";

const evidence = (id: string, kind: "Photo" | "Audio") => ({
    evidenceId: id,
    kind,
    contentType: kind === "Photo" ? "image/jpeg" : "audio/webm",
    url: `https://example.test/${id}`,
    createdAt: "2026-12-15T10:00:00Z",
});

const item: CheckWorkItem = {
    childId: "c1",
    childName: "Lwazi",
    avatar: "fox",
    assignmentId: "a1",
    missionKey: "create-1",
    questTitle: "Juice Lab",
    missionTitle: "Design a label",
    pillar: "Create",
    completedAt: "2026-12-15T10:00:00Z",
    reflection: null,
    evidence: [
        evidence("e1", "Photo"),
        evidence("e2", "Audio"),
        evidence("e3", "Photo"),
    ],
};

describe("splitEvidence", () => {
    it("separates photos from voice notes and keeps order", () => {
        const { photos, voiceNotes } = splitEvidence(item);
        expect(photos.map((e) => e.evidenceId)).toEqual(["e1", "e3"]);
        expect(voiceNotes.map((e) => e.evidenceId)).toEqual(["e2"]);
    });
});

describe("labels", () => {
    it("writes alt text from the mission title", () => {
        expect(photoAlt(item)).toBe("Photo of Design a label");
    });
    it("numbers voice notes only when there are several", () => {
        expect(voiceNoteLabel(item, 0, 1)).toBe("Voice note of Design a label");
        expect(voiceNoteLabel(item, 1, 2)).toBe(
            "Voice note 2 of Design a label",
        );
    });
    it("keys a row by project and mission", () => {
        expect(itemKey(item)).toBe("a1:create-1");
    });
    it("counts what is waiting", () => {
        expect(toCheckText(3)).toBe("3 to check");
    });
});

describe("toConfirmOutcome", () => {
    it("treats 2xx as done", () => {
        expect(toConfirmOutcome(204, false)).toEqual({ kind: "done" });
    });
    it("treats 404 and 409 as a stale list", () => {
        expect(toConfirmOutcome(404, false).kind).toBe("stale");
        expect(toConfirmOutcome(409, false).kind).toBe("stale");
    });
    it("reports a lock only when the 403 is a kid-mode or child-session one", () => {
        expect(toConfirmOutcome(403, true).kind).toBe("locked");
        expect(toConfirmOutcome(403, false).kind).toBe("unknown");
    });
    it("notices a signed-out parent", () => {
        expect(toConfirmOutcome(401, false).kind).toBe("signed_out");
    });
});

describe("noteForConfirm", () => {
    it("thanks the parent on success", () => {
        expect(
            noteForConfirm({ kind: "done" }, "Lwazi", "Design a label"),
        ).toBe("Confirmed Lwazi’s work on Design a label.");
    });
    it("stays quiet when the area is locked", () => {
        expect(
            noteForConfirm({ kind: "locked" }, "Lwazi", "Design a label"),
        ).toBeUndefined();
    });
});
