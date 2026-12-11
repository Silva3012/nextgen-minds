import type { LibraryOffer } from "../libraryOffer";
import { genericMessage, type QuestRequestError } from "../requestProblems";
import { LibraryOfferCard } from "./LibraryOfferCard";

type Props = {
    offer: LibraryOffer;
    busy: boolean;
    offerError?: QuestRequestError;
    failed: boolean;
    onTry: () => void;
    onMakeNew: () => void;
};

/** The library offer with the right message when copying or creating went wrong. */
export function NewProjectOffer({
    offer,
    busy,
    offerError,
    failed,
    onTry,
    onMakeNew,
}: Readonly<Props>) {
    const message = offerError
        ? offerError.kind === "limit"
            ? offerError.message
            : genericMessage
        : failed
          ? genericMessage
          : undefined;
    return (
        <LibraryOfferCard
            offer={offer}
            pending={busy}
            message={message}
            onTry={onTry}
            onMakeNew={onMakeNew}
        />
    );
}
