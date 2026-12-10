import type { components } from "@/lib/api/schema";
import { browserApi } from "./browserClient";
import { toAddChildErrors, type AddChildErrors } from "../children";

export type ChildSummary = components["schemas"]["ChildSummary"];
type AddChildInput = components["schemas"]["AddChildRequest"];

export type AddChildOutcome =
    { ok: true; child: ChildSummary } | { ok: false; errors: AddChildErrors };

export async function listChildren(): Promise<ChildSummary[]> {
    const { data, response } = await browserApi.GET("/children");
    if (!data) throw new Error(`Listing children failed (${response.status})`);
    return data;
}

/** Expected failures come back as values; only network failures throw. */
export async function addChild(input: AddChildInput): Promise<AddChildOutcome> {
    const { data, response, error } = await browserApi.POST("/children", {
        body: input,
    });
    if (data) return { ok: true, child: data };
    return { ok: false, errors: toAddChildErrors(response.status, error) };
}
