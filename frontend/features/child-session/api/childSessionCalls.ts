import { browserApi } from "@/features/families/api/browserClient";
import type { components } from "@/lib/api/schema";
import { toChildLoginError, type ChildLoginError } from "../childSession";

type StartInput = { childId: string; pin: string };
type ChildSession = components["schemas"]["ChildSession"];

export type StartOutcome =
    { ok: true; session: ChildSession } | { ok: false; error: ChildLoginError };

/** Expected failures come back as values; only network failures throw. */
export async function startChildSession(
    input: StartInput,
): Promise<StartOutcome> {
    const { data, response, error } = await browserApi.POST(
        "/auth/child-session",
        { body: input },
    );
    if (data) return { ok: true, session: data };
    return { ok: false, error: toChildLoginError(response.status, error) };
}

export async function endChildSession(): Promise<void> {
    const { response } = await browserApi.DELETE("/auth/child-session");
    if (!response.ok)
        throw new Error(`Ending the child session failed (${response.status})`);
}
