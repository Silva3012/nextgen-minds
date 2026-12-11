import type { components } from "@/lib/api/schema";
import { timeSummary } from "./interests";

export type LibraryOffer = components["schemas"]["LibraryOffer"];

/** "Music + Food", the same joining as the project header. */
export function offerInterestsText(offer: LibraryOffer): string {
    return offer.interests.join(" + ");
}

/** "6 sessions · about 45 minutes each". The API sends whole numbers as `number | string`. */
export function offerTimeText(offer: LibraryOffer): string {
    return timeSummary(Number(offer.sessions), Number(offer.minutesPerSession));
}

/** "7 missions", or "1 mission". */
export function offerMissionsText(offer: LibraryOffer): string {
    const count = Number(offer.missionCount);
    return count === 1 ? "1 mission" : `${count} missions`;
}
