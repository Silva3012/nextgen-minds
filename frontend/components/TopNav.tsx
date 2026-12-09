import Link from "next/link";

type TopNavProps = { children?: React.ReactNode };

/** The top bar shared by every page. Page-specific actions go in `children`. */
export function TopNav({ children }: TopNavProps) {
    return (
        <header className="border-b border-border">
            <div className="mx-auto flex max-w-[1200px] flex-wrap items-center justify-between gap-3 px-6 py-3.5">
                <Link
                    href="/"
                    className="inline-flex min-h-11 items-center font-heading text-xl font-bold text-foreground hover:text-foreground"
                >
                    NextGen Minds
                </Link>
                {children}
            </div>
        </header>
    );
}
