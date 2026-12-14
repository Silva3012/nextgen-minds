import { beforeEach, describe, expect, it, vi } from "vitest";
import { EvidenceError, toEvidenceProblem } from "../evidenceProblems";
import * as calls from "./evidenceCalls";
import { uploadEvidence, type UploadJob } from "./uploadEvidence";

vi.mock("./evidenceCalls");

const target = {
    evidenceId: "e1",
    uploadUrl: "https://storage.test/x",
    headers: {},
} as unknown as Awaited<ReturnType<typeof calls.requestUploadUrl>>;

const job: UploadJob = {
    assignmentId: "a1",
    missionKey: "m1",
    kind: "Audio",
    source: new Blob(["abc"], { type: "audio/webm" }),
    contentType: "audio/webm",
};

const run = () => uploadEvidence(job, () => undefined);

beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(calls.requestUploadUrl).mockResolvedValue(target);
    vi.mocked(calls.putToStorage).mockResolvedValue();
    vi.mocked(calls.confirmUpload).mockResolvedValue();
    vi.mocked(calls.deleteEvidence).mockResolvedValue();
});

describe("uploadEvidence", () => {
    it("keeps the item when everything works", async () => {
        await run();
        expect(calls.deleteEvidence).not.toHaveBeenCalled();
    });

    it("removes the half-made item when sending to storage fails", async () => {
        vi.mocked(calls.putToStorage).mockRejectedValue(new Error("down"));
        await expect(run()).rejects.toBeInstanceOf(EvidenceError);
        expect(calls.deleteEvidence).toHaveBeenCalledWith("e1");
    });

    it("removes the item when the confirm is refused with a 4xx", async () => {
        vi.mocked(calls.confirmUpload).mockRejectedValue(
            new EvidenceError(toEvidenceProblem(409, {}), 409),
        );
        await expect(run()).rejects.toBeInstanceOf(EvidenceError);
        expect(calls.deleteEvidence).toHaveBeenCalledWith("e1");
    });

    it.each([
        ["the answer is lost", new TypeError("Failed to fetch")],
        [
            "the server errors",
            new EvidenceError(toEvidenceProblem(503, {}), 503),
        ],
    ])(
        "leaves the item alone when %s, as it may already be Ready",
        async (_name, failure) => {
            vi.mocked(calls.confirmUpload).mockRejectedValue(failure);
            await expect(run()).rejects.toBeInstanceOf(EvidenceError);
            expect(calls.deleteEvidence).not.toHaveBeenCalled();
        },
    );
});
