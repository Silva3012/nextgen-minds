type PdfDownloadLinkProps = {
    /** Same-origin path; Next rewrites /api/* to the backend. */
    href: string;
    children: React.ReactNode;
    /** Names the child for a screen reader when several links sit on one page. */
    ariaLabel?: string;
};

/** A plain download link styled as an outline pill button. */
export function PdfDownloadLink({
    href,
    children,
    ariaLabel,
}: PdfDownloadLinkProps) {
    return (
        <a
            href={href}
            download
            aria-label={ariaLabel}
            className="inline-flex min-h-11 items-center justify-center rounded-full border border-input-border px-5 text-sm font-semibold text-foreground hover:text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
        >
            {children}
        </a>
    );
}
