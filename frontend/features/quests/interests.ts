import type { components } from "@/lib/api/schema";

export const MAX_INTERESTS = 3;

export const VISIBLE_INTERESTS = 8;
export const SURPRISE_COUNT = 2;

/** One pickable interest, as the server sends it. */
export type Interest = components["schemas"]["InterestOption"];

/** Returns a number in [0, 1), like `Math.random`. Injected so tests are repeatable. */
export type RandomSource = () => number;

/** Fisher-Yates on a copy. */
function shuffled<T>(items: readonly T[], random: RandomSource): T[] {
    const copy = [...items];
    for (let i = copy.length - 1; i > 0; i--) {
        const j = Math.floor(random() * (i + 1));
        const a = copy[i];
        const b = copy[j];
        if (a === undefined || b === undefined) continue;
        copy[i] = b;
        copy[j] = a;
    }
    return copy;
}

/**
 * Chooses the keys to show: picked ones first (they never vanish), then ones not shown last
 * time, then, only if still short, ones that were shown. Never repeats a key. Fewer than
 * eight interests in total are all shown.
 */
export function pickVisible(
    all: readonly Interest[],
    picked: readonly string[],
    previouslyShown: readonly string[],
    random: RandomSource,
    count: number = VISIBLE_INTERESTS,
): string[] {
    const keys = all.map((i) => i.key);
    if (keys.length <= count) return keys;
    const kept = picked.filter((k) => keys.includes(k)).slice(0, count);
    const rest = keys.filter((k) => !kept.includes(k));
    const unseen = shuffled(
        rest.filter((k) => !previouslyShown.includes(k)),
        random,
    );
    const seen = shuffled(
        rest.filter((k) => previouslyShown.includes(k)),
        random,
    );
    return [...kept, ...unseen, ...seen].slice(0, count);
}

/** Two different random interests. */
export function surpriseMe(
    all: readonly Interest[],
    random: RandomSource,
    count: number = SURPRISE_COUNT,
): string[] {
    return shuffled(
        all.map((i) => i.key),
        random,
    ).slice(0, count);
}

/** "Robots and Oceans" (or one name, or an empty string). */
export function joinLabels(
    all: readonly Interest[],
    keys: readonly string[],
): string {
    const labels = keys
        .map((k) => all.find((i) => i.key === k)?.label)
        .filter((l): l is string => l !== undefined);
    return labels.join(" and ");
}

export const NOTICED_MAX_LENGTH = 100;
export const DEFAULT_SESSIONS = 6;
export const DEFAULT_MINUTES = 45;
export const sessionChoices = [3, 4, 5, 6, 7, 8, 9, 10] as const;
export const minuteChoices = [15, 30, 45, 60, 75, 90] as const;

export type ToggleResult = {
    selected: readonly string[];
    /** True when a tap was ignored because three are already picked. */
    blocked: boolean;
};

/** Picks or unpicks an interest. A fourth pick does nothing and says so with `blocked`. */
export function toggleInterest(
    selected: readonly string[],
    key: string,
): ToggleResult {
    if (selected.includes(key))
        return { selected: selected.filter((k) => k !== key), blocked: false };
    if (selected.length >= MAX_INTERESTS) return { selected, blocked: true };
    return { selected: [...selected, key], blocked: false };
}

export const limitMessage =
    "You can pick up to 3. Tap one you picked to swap it.";

/** The button is ready once there is at least one interest or some noticed text. */
export function canGenerate(
    selected: readonly string[],
    noticed: string,
): boolean {
    return selected.length > 0 || noticed.trim().length > 0;
}

/** "6 sessions · about 45 minutes each" */
export function timeSummary(sessions: number, minutes: number): string {
    return `${sessions} sessions · about ${minutes} minutes each`;
}
