import type { components } from "@/lib/api/schema";

export type HealthResponse = components["schemas"]["HealthResponse"];

export type HealthView =
    | { kind: "healthy"; version: string; database: "Healthy" }
    | {
          kind: "unhealthy";
          version: string;
          database: HealthResponse["database"];
      }
    | { kind: "unreachable" };

/** Maps the API answer (or null when it could not be read) to what the card shows. */
export function toHealthView(response: HealthResponse | null): HealthView {
    if (response === null) return { kind: "unreachable" };
    if (response.status === "Healthy" && response.database === "Healthy") {
        return {
            kind: "healthy",
            version: response.version,
            database: "Healthy",
        };
    }
    return {
        kind: "unhealthy",
        version: response.version,
        database: response.database,
    };
}

/** Runtime check: the body of an error response is not guaranteed to be our JSON. */
export function isHealthResponse(value: unknown): value is HealthResponse {
    if (typeof value !== "object" || value === null) return false;
    const v = value as Record<string, unknown>;
    const isState = (s: unknown) => s === "Healthy" || s === "Unhealthy";
    return (
        isState(v.status) &&
        isState(v.database) &&
        typeof v.version === "string"
    );
}
