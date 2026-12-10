import type { components } from "@/lib/api/schema";
import { browserApi } from "./browserClient";
import {
    toAddChildErrors,
    toSetPinErrors,
    type AddChildErrors,
} from "../children";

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

export type SetPinOutcome =
    { ok: true } | { ok: false; errors: AddChildErrors };

export async function setChildPin(input: {
    id: string;
    pin: string;
}): Promise<SetPinOutcome> {
    const { response, error } = await browserApi.PUT("/children/{id}/pin", {
        params: { path: { id: input.id } },
        body: { pin: input.pin },
    });
    if (response.ok) return { ok: true };
    return { ok: false, errors: toSetPinErrors(response.status, error) };
}
