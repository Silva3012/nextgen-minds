import type { components } from "@/lib/api/schema";
import { browserApi } from "./browserClient";
import {
    toSignInError,
    toSignUpErrors,
    type SignInError,
    type SignUpErrors,
} from "../problems";

type SignUpInput = components["schemas"]["SignUpRequest"];
type SignInInput = components["schemas"]["SignInRequest"];

export type SignUpOutcome = { ok: true } | { ok: false; errors: SignUpErrors };
export type SignInOutcome = { ok: true } | { ok: false; error: SignInError };

/** Expected failures come back as values; only network failures throw. */
export async function signUp(input: SignUpInput): Promise<SignUpOutcome> {
    const { response, error } = await browserApi.POST("/auth/signup", {
        body: input,
    });
    if (response.ok) return { ok: true };
    return { ok: false, errors: toSignUpErrors(response.status, error) };
}

export async function signIn(input: SignInInput): Promise<SignInOutcome> {
    const { response, error } = await browserApi.POST("/auth/signin", {
        body: input,
    });
    if (response.ok) return { ok: true };
    return { ok: false, error: toSignInError(response.status, error) };
}

export async function signOut(): Promise<void> {
    const { response } = await browserApi.POST("/auth/signout");
    if (!response.ok) throw new Error(`Sign out failed (${response.status})`);
}

/** Turns on kid mode for this browser: the parent area stays locked until the next sign-in. */
export async function turnOnKidMode(): Promise<void> {
    const { response } = await browserApi.POST("/auth/kid-mode");
    if (!response.ok) throw new Error(`Kid mode failed (${response.status})`);
}
