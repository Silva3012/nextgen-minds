import type { components } from "@/lib/api/schema";
import { browserApi } from "@/features/families/api/browserClient";
import { toDeleteErrors, type DeleteErrors } from "../deleteFamily";

type DeleteInput = components["schemas"]["DeleteFamilyRequest"];

export type DeleteOutcome = { ok: true } | { ok: false; errors: DeleteErrors };

/** Expected failures come back as values; only network failures throw. */
export async function deleteFamily(input: DeleteInput): Promise<DeleteOutcome> {
    const { response, error } = await browserApi.POST("/families/me/delete", {
        body: input,
    });
    if (response.ok) return { ok: true };
    return { ok: false, errors: toDeleteErrors(response.status, error) };
}
