import createClient from "openapi-fetch";
import type { paths } from "@/lib/api/schema";

/** Typed client for the browser. Goes through the Next `/api` rewrite so cookies stay same-origin. */
export const browserApi = createClient<paths>({ baseUrl: "/api" });
