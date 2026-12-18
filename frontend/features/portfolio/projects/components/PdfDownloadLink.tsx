"use client";

import { useMutation } from "@tanstack/react-query";
import { fetchPdf } from "../api/fetchPdf";
import { genericPdfMessage } from "../pdfDownload";

type PdfDownloadLinkProps = {
    /** Same-origin path; Next rewrites /api/* to the backend. */
    href: string;
    children: React.ReactNode;
    /** Names the child for a screen reader when several links sit on one page. */
    ariaLabel?: string;
};

/** Starts the browser download from a fetched file, then frees the temporary address. */
function saveFile(url: string, filename: string) {
    const link = document.createElement("a");
    link.href = url;
    link.download = filename;
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 10_000);
}

/** An outline pill link that downloads a PDF and shows a kind message if the server says to wait. */
export function PdfDownloadLink({
    href,
    children,
    ariaLabel,
}: PdfDownloadLinkProps) {
    const download = useMutation({
        mutationFn: () => fetchPdf(href),
        onSuccess: (outcome) => {
            if (outcome.kind === "ready")
                saveFile(outcome.url, outcome.filename);
        },
    });
    const message = download.isError
        ? genericPdfMessage
        : download.data?.kind === "message"
          ? download.data.message
          : undefined;

    return (
        <div className="flex flex-col items-center gap-2">
            <a
                href={href}
                download
                aria-label={ariaLabel}
                aria-disabled={download.isPending}
                onClick={(event) => {
                    // With JavaScript we fetch the file so a "slow down" answer can be shown kindly.
                    event.preventDefault();
                    if (!download.isPending) download.mutate();
                }}
                className="inline-flex min-h-11 items-center justify-center rounded-full border border-input-border px-5 text-sm font-semibold text-foreground hover:text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent aria-disabled:opacity-60"
            >
                {download.isPending ? "Making your PDF…" : children}
            </a>
            {message ? (
                <p
                    role="alert"
                    className="max-w-[260px] text-center text-sm text-warning"
                >
                    {message}
                </p>
            ) : null}
        </div>
    );
}
