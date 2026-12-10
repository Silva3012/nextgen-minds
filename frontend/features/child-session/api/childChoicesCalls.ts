import { browserApi } from "@/features/families/api/browserClient";
import type { components } from "@/lib/api/schema";

export type ChildChoice = components["schemas"]["ChildChoice"];

/** The picker's list. Works in kid mode, unlike `/children`. */
export async function listChildChoices(): Promise<ChildChoice[]> {
    const { data, response } = await browserApi.GET(
        "/auth/child-session/choices",
    );
    if (!data)
        throw new Error(`Listing child choices failed (${response.status})`);
    return data;
}
