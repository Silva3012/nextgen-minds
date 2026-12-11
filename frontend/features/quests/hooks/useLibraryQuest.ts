"use client";

import { useMutation } from "@tanstack/react-query";
import { copyLibraryQuest, matchLibraryQuest } from "../api/libraryCalls";
import type { NewProjectInput } from "../api/questRequestCalls";

export function useMatchLibraryQuest() {
    return useMutation({ mutationFn: matchLibraryQuest });
}

export function useCopyLibraryQuest() {
    return useMutation({
        mutationFn: (args: {
            libraryQuestId: string;
            input: NewProjectInput;
        }) => copyLibraryQuest(args.libraryQuestId, args.input),
    });
}
