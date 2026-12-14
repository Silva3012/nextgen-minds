/** Best first. Chrome and Firefox make webm or ogg; Safari makes mp4. */
export const recorderTypes = [
    "audio/webm;codecs=opus",
    "audio/webm",
    "audio/mp4",
    "audio/ogg;codecs=opus",
    "audio/ogg",
] as const;

/** The first type the browser can record, or undefined when none works. */
export function pickRecorderType(
    isSupported: (type: string) => boolean,
): string | undefined {
    return recorderTypes.find((type) => isSupported(type));
}
