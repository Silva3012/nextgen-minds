"use client";

import { useExportDownload } from "../hooks/useExportDownload";

/** One button that downloads everything we hold about the family as a ZIP. */
export function DownloadSection() {
    const download = useExportDownload();
    return (
        <section
            aria-labelledby="download-heading"
            className="flex flex-col items-start gap-4 rounded-card bg-surface p-7"
        >
            <h2 id="download-heading" className="font-heading text-2xl">
                Download your family&apos;s data
            </h2>
            <p className="text-muted">
                You get one ZIP file. It has your details, your children, their
                projects, and the photos and audio of their work. Big families
                can take a little while.
            </p>
            <button
                type="button"
                onClick={download.start}
                disabled={download.isPending}
                aria-busy={download.isPending}
                className="inline-flex min-h-11 items-center justify-center rounded-full border border-input-border px-6 text-base font-semibold hover:border-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
            >
                {download.isPending
                    ? "Getting your files…"
                    : "Download my family's data"}
            </button>
            <p role="status" className="text-sm text-muted">
                {download.done ? "Your download has started." : null}
            </p>
            {download.message ? (
                <p role="alert" className="text-sm text-warning">
                    {download.message}
                </p>
            ) : null}
        </section>
    );
}
