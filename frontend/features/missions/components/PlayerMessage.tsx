import Link from "next/link";

export const linkButton =
    "inline-flex h-[52px] items-center justify-center rounded-full bg-accent px-7 text-base font-bold text-on-accent hover:text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent";

/** A calm card for loading, errors and the finished screen. */
export function PlayerMessage({
    title,
    children,
    homeLink = false,
}: Readonly<{
    title: string;
    children?: React.ReactNode;
    homeLink?: boolean;
}>) {
    return (
        <section
            role="status"
            className="flex max-w-[560px] flex-col items-start gap-4 rounded-card bg-surface p-7"
        >
            <h1 className="font-heading text-3xl leading-tight">{title}</h1>
            {children}
            {homeLink ? (
                <Link href="/" className={linkButton}>
                    Back home
                </Link>
            ) : null}
        </section>
    );
}
