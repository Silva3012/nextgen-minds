import type { components } from "@/lib/api/schema";

export type EvidenceItem = components["schemas"]["EvidenceView"];
export type EvidenceKind = components["schemas"]["EvidenceKind"];
export type MissionEvidence = components["schemas"]["MissionEvidenceView"];

/** Limits from D-028. The server checks them again; these keep the screen honest. */
export const maxPerKind: Record<EvidenceKind, number> = {
    Photo: 3,
    Audio: 2,
};
export const maxPhotoBytes = 2 * 1024 * 1024;
export const maxAudioBytes = 3 * 1024 * 1024;
export const maxReflectionLength = 280;
export const maxRecordingSeconds = 60;

export const finishHint = "Add a photo or voice note first.";
export const photoHint = "Photo of your work, not you.";

export function itemsOfKind(
    items: readonly EvidenceItem[],
    kind: EvidenceKind,
): EvidenceItem[] {
    return items.filter((item) => item.kind === kind);
}

export function hasEvidence(items: readonly EvidenceItem[] | undefined) {
    return (items?.length ?? 0) > 0;
}

export function canAddMore(
    items: readonly EvidenceItem[],
    kind: EvidenceKind,
): boolean {
    return itemsOfKind(items, kind).length < maxPerKind[kind];
}

/** "Photo 2" or "Voice note 1": the position among items of the same kind. */
export function itemLabel(
    items: readonly EvidenceItem[],
    item: EvidenceItem,
): string {
    const same = itemsOfKind(items, item.kind);
    const position = same.findIndex((s) => s.evidenceId === item.evidenceId);
    return `${item.kind === "Photo" ? "Photo" : "Voice note"} ${position + 1}`;
}

/** "0:07" for the recorder clock. */
export function clockText(seconds: number): string {
    const whole = Math.max(0, Math.floor(seconds));
    const rest = String(whole % 60).padStart(2, "0");
    return `${Math.floor(whole / 60)}:${rest}`;
}

const reflectionMessages: Record<string, string> = {
    reflection_too_long: "That is a bit long. Keep it to 280 letters.",
    reflection_not_allowed: "Please use different words.",
    reflection_personal_details:
        "Please leave out numbers, emails and links. Keep it about your work.",
};

export const reflectionFallback = "We could not save that. Please try again.";

/** Friendly text for a `fieldCodes.text` code from the reflection endpoint. */
export function reflectionMessage(code: string | undefined): string {
    return (code ? reflectionMessages[code] : undefined) ?? reflectionFallback;
}
