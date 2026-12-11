"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import type { NewProjectInput } from "../api/questRequestCalls";
import type { LibraryOffer } from "../libraryOffer";
import type { QuestRequestError } from "../requestProblems";
import { useCopyLibraryQuest, useMatchLibraryQuest } from "./useLibraryQuest";
import { useCreateQuestRequest } from "./useCreateQuestRequest";

type Pending = { offer: LibraryOffer; input: NewProjectInput };

/**
 * What happens when a child presses "Generate my project":
 * look for an approved project in the library first (not when they typed their own idea),
 * show it as an offer, or make a new one the usual way.
 */
export function useNewProjectFlow() {
    const router = useRouter();
    const create = useCreateQuestRequest();
    const match = useMatchLibraryQuest();
    const copy = useCopyLibraryQuest();
    const [offered, setOffered] = useState<Pending | undefined>();
    const [error, setError] = useState<QuestRequestError | undefined>();
    const [offerError, setOfferError] = useState<
        QuestRequestError | undefined
    >();

    function makeNew(input: NewProjectInput) {
        setError(undefined);
        setOfferError(undefined);
        create.mutate(input, {
            onSuccess: (outcome) => {
                if (outcome.ok) {
                    router.replace(`/projects/new/${outcome.id}`);
                    return;
                }
                setOffered(undefined);
                if (outcome.error.kind === "signed_out")
                    router.replace("/login/child");
                else setError(outcome.error);
            },
        });
    }

    function submit(input: NewProjectInput) {
        setError(undefined);
        if (input.noticed) return makeNew(input);
        match.mutate(input, {
            onSuccess: (outcome) => {
                if (outcome.kind === "offer")
                    setOffered({ offer: outcome.offer, input });
                else if (outcome.kind === "none") makeNew(input);
                else if (outcome.error.kind === "signed_out")
                    router.replace("/login/child");
                else if (outcome.error.kind === "fields")
                    setError(outcome.error);
                // Matching is only a shortcut: if it fails, make a new project as usual.
                else makeNew(input);
            },
            onError: () => makeNew(input),
        });
    }

    function tryIt() {
        if (!offered) return;
        const { offer, input } = offered;
        setOfferError(undefined);
        copy.mutate(
            { libraryQuestId: offer.libraryQuestId, input },
            {
                onSuccess: (outcome) => {
                    if (outcome.kind === "copied")
                        router.push(`/projects/${outcome.questId}`);
                    else if (outcome.kind === "fallback") makeNew(input);
                    else if (outcome.error.kind === "signed_out")
                        router.replace("/login/child");
                    else setOfferError(outcome.error);
                },
            },
        );
    }

    return {
        offer: offered?.offer,
        error,
        offerError,
        copyFailed: copy.isError,
        createFailed: create.isError,
        checking: match.isPending,
        busy: create.isPending || copy.isPending,
        submit,
        tryIt,
        makeNewFromOffer: () => offered && makeNew(offered.input),
    };
}
