import {
    photoAlt,
    splitEvidence,
    voiceNoteLabel,
    type CheckWorkItem,
} from "../checkWorkView";

/** Photo thumbnails (tap to open full size in a new tab) and a player for each voice note. */
export function EvidenceThumbs({ item }: Readonly<{ item: CheckWorkItem }>) {
    const { photos, voiceNotes } = splitEvidence(item);
    return (
        <div className="flex flex-col gap-3">
            {photos.length > 0 ? (
                <ul aria-label="Photos" className="flex flex-wrap gap-3">
                    {photos.map((photo) => (
                        <li key={photo.evidenceId}>
                            <a
                                href={photo.url}
                                target="_blank"
                                rel="noopener noreferrer"
                                aria-label={`Open full size: ${photoAlt(item)}`}
                                className="block min-h-11 min-w-11 rounded-input focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                            >
                                {/* A plain img on purpose: the link is a short-lived storage link, not something to optimise or cache. */}
                                {/* eslint-disable-next-line @next/next/no-img-element */}
                                <img
                                    src={photo.url}
                                    alt={photoAlt(item)}
                                    className="size-24 rounded-input bg-background object-cover"
                                />
                            </a>
                        </li>
                    ))}
                </ul>
            ) : null}
            {voiceNotes.length > 0 ? (
                <ul aria-label="Voice notes" className="flex flex-col gap-2">
                    {voiceNotes.map((note, index) => (
                        <li key={note.evidenceId}>
                            <audio
                                controls
                                src={note.url}
                                aria-label={voiceNoteLabel(
                                    item,
                                    index,
                                    voiceNotes.length,
                                )}
                                className="h-11 w-full max-w-[420px]"
                            />
                        </li>
                    ))}
                </ul>
            ) : null}
        </div>
    );
}
