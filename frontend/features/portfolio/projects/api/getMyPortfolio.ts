import { cookies } from "next/headers";
import { createApiClient } from "@/lib/apiClient";
import type { PortfolioView } from "../projectsView";

/** The signed-in child's portfolio, or null when it could not be loaded. */
export async function getMyPortfolio(): Promise<PortfolioView | null> {
    try {
        const cookieStore = await cookies();
        const { data } = await createApiClient().GET("/me/portfolio", {
            headers: { cookie: cookieStore.toString() },
        });
        return data ?? null;
    } catch {
        return null;
    }
}
