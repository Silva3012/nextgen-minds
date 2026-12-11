import type { LibraryOffer } from "../libraryOffer";
import {
    offerInterestsText,
    offerMissionsText,
    offerTimeText,
} from "../libraryOffer";

type Props = {
    offer: LibraryOffer;
    pending: boolean;
    message?: string;
    onTry: () => void;
    onMakeNew: () => void;
};

const focus =
    "focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60";

/** Offer of an approved project that already exists (S2.4). Plain text only. */
export function LibraryOfferCard({
    offer,
    pending,
    message,
    onTry,
    onMakeNew,
}: Readonly<Props>) {
    return (
        <section
            aria-labelledby="library-offer-title"
            className="flex max-w-[640px] flex-col gap-5 rounded-card bg-surface p-6"
        >
            <div className="flex flex-col gap-2">
                <p className="text-[13px] font-semibold tracking-[0.06em] text-muted uppercase">
                    {offerInterestsText(offer)}
                </p>
                <p role="status" className="text-lg text-foreground">
                    A project like this already exists. Try it or make a new
                    one.
                </p>
                <h2
                    id="library-offer-title"
                    className="font-heading text-2xl font-bold text-foreground"
                >
                    {offer.title}
                </h2>
                <p className="text-muted">
                    {offerMissionsText(offer)} · {offerTimeText(offer)}
                </p>
            </div>
            {message ? (
                <p role="alert" className="text-warning">
                    {message}
                </p>
            ) : null}
            <div className="flex flex-wrap gap-3">
                <button
                    type="button"
                    onClick={onTry}
                    disabled={pending}
                    className={`h-[52px] rounded-full bg-accent px-7 text-base font-bold text-on-accent hover:bg-accent-hover ${focus}`}
                >
                    {pending ? "Getting it…" : "Try it"}
                </button>
                <button
                    type="button"
                    onClick={onMakeNew}
                    disabled={pending}
                    className={`h-[52px] rounded-full border-2 border-input-border px-7 text-base font-semibold text-foreground ${focus}`}
                >
                    Make a new one
                </button>
            </div>
        </section>
    );
}
