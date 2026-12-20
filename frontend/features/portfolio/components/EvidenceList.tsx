"use client";

import { itemLabel, type EvidenceItem } from "../evidenceView";
import { smallButton } from "./evidenceStyles";

type EvidenceListProps = {
    items: readonly EvidenceItem[];
    removing: string | undefined;
    onRemove: (evidenceId: string) => void;
    /** Called when a link stops working (they last five minutes): ask for fresh ones. */
    onExpired: () => void;
};

/** Thumbnails for photos and a player for each voice note, each with a Remove button. */
export function EvidenceList({
    items,
    removing,
    onRemove,
    onExpired,
}: Readonly<EvidenceListProps>) {
    if (items.length === 0) return null;
    return (
        <ul aria-label="What you added" className="flex flex-col gap-3">
            {items.map((item) => {
                const label = itemLabel(items, item);
                return (
                    <li
                        key={item.evidenceId}
                        className="flex flex-wrap items-center gap-3"
                    >
                        {item.kind === "Photo" ? (
                            // A plain img on purpose: the link is a short-lived storage link, not something to optimise or cache.
                            // eslint-disable-next-line @next/next/no-img-element
                            <img
                                src={item.url}
                                alt={label}
                                onError={onExpired}
                                className="size-20 rounded-input bg-background object-cover"
                            />
                        ) : (
                            <audio
                                controls
                                src={item.url}
                                aria-label={label}
                                onError={onExpired}
                                className="h-11 min-w-0 flex-1"
                            />
                        )}
                        <button
                            type="button"
                            aria-label={`Remove ${label.toLowerCase()}`}
                            disabled={removing === item.evidenceId}
                            onClick={() => onRemove(item.evidenceId)}
                            className={smallButton}
                        >
                            {removing === item.evidenceId
                                ? "Removing…"
                                : "Remove"}
                        </button>
                    </li>
                );
            })}
        </ul>
    );
}
