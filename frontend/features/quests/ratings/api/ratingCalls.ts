import { browserApi } from "@/features/families/api/browserClient";
import { fieldCode, toAdultLock } from "@/features/families/problems";
import {
    messageForCode,
    toRatableProject,
    toSaveOutcome,
    type RatableProject,
    type RatingFieldErrors,
    type SaveOutcome,
    type Stars,
} from "../ratingsView";

export async function listRatings(): Promise<RatableProject[]> {
    const { data, response } = await browserApi.GET("/parent/ratings");
    if (data) return data.map(toRatableProject);
    throw new Error(`Listing ratings failed (${response.status})`);
}

export type SaveRatingInput = {
    questId: string;
    stars: Stars;
    comment: string | null;
};

export async function saveRating(input: SaveRatingInput): Promise<SaveOutcome> {
    const { response, error } = await browserApi.PUT(
        "/quests/{questId}/rating",
        {
            params: { path: { questId: input.questId } },
            body: { stars: input.stars, comment: input.comment },
        },
    );
    const errors: RatingFieldErrors = {};
    if (response.status === 400) {
        const stars = messageForCode("stars", fieldCode(error, "stars"));
        const comment = messageForCode("comment", fieldCode(error, "comment"));
        if (stars) errors.stars = stars;
        if (comment) errors.comment = comment;
    }
    return toSaveOutcome(
        response.status,
        toAdultLock(response.status, error) !== undefined,
        errors,
    );
}
