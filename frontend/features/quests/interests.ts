export const MAX_INTERESTS = 3;

export const interestOptions = [
    { key: "football", label: "Football" },
    { key: "music", label: "Music" },
    { key: "animals", label: "Animals" },
    { key: "food", label: "Food" },
    { key: "fashion", label: "Fashion" },
    { key: "gaming", label: "Gaming" },
    { key: "space", label: "Space" },
    { key: "nature", label: "Nature" },
] as const;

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
