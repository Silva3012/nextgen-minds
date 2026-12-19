"use client";

import { useMutation } from "@tanstack/react-query";
import { fetchExport } from "../api/fetchExport";
import { saveFile } from "../api/saveFile";
import { genericExportMessage } from "../exportDownload";

/** Downloads the family ZIP and gives back a kind message if it could not. */
export function useExportDownload() {
    const download = useMutation({
        mutationFn: () => fetchExport(),
        onSuccess: (outcome) => {
            if (outcome.kind === "ready")
                saveFile(outcome.url, outcome.filename);
        },
    });
    const message = download.isError
        ? genericExportMessage
        : download.data?.kind === "message"
          ? download.data.message
          : undefined;
    const done = download.data?.kind === "ready";
    return {
        start: () => download.mutate(),
        isPending: download.isPending,
        message,
        done,
    };
}
