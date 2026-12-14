import { beforeEach, describe, expect, it, vi } from "vitest";

const get = vi.fn();
vi.mock("next/headers", () => ({
    cookies: async () => ({ toString: () => "a=b" }),
}));
vi.mock("@/lib/apiClient", () => ({ createApiClient: () => ({ GET: get }) }));

import { getCurrentAssignment } from "./getCurrentAssignment";

describe("getCurrentAssignment", () => {
    beforeEach(() => {
        get.mockReset();
    });

    it("returns the assignment on 200", async () => {
        const data = { assignmentId: "a1" };
        get.mockResolvedValue({ data, response: { status: 200 } });
        expect(await getCurrentAssignment()).toEqual(data);
    });

    it("returns null on 204 (nothing current)", async () => {
        get.mockResolvedValue({ data: undefined, response: { status: 204 } });
        expect(await getCurrentAssignment()).toBeNull();
    });

    it("returns null on a server error", async () => {
        get.mockResolvedValue({ data: undefined, response: { status: 500 } });
        expect(await getCurrentAssignment()).toBeNull();
    });

    it("returns null, not a throw, when the call fails", async () => {
        get.mockImplementation(
            () =>
                new Promise((_, reject) =>
                    setTimeout(() => reject(new Error("network down")), 0),
                ),
        );
        expect(await getCurrentAssignment()).toBeNull();
    });
});
