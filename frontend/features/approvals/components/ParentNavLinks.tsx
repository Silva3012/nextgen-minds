"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

type ParentNavLinksProps = { waiting: number; toCheck: number };

const base =
    "inline-flex min-h-11 items-center gap-2 rounded-full px-4 text-[15px] font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent";

/** Approvals and Check work (each with how many wait) My children and Settings. */
export function ParentNavLinks({
    waiting,
    toCheck,
}: Readonly<ParentNavLinksProps>) {
    const pathname = usePathname();
    const onApprovals = pathname.startsWith("/parent/approvals");
    const onCheckWork = pathname.startsWith("/parent/check-work");
    const onSettings = pathname.startsWith("/parent/settings");
    const state = (on: boolean) =>
        on ? "bg-surface text-foreground" : "text-muted hover:text-foreground";
    return (
        <nav aria-label="Parent" className="flex flex-wrap gap-1.5">
            <Link
                href="/parent/approvals"
                aria-current={onApprovals ? "page" : undefined}
                className={`${base} ${state(onApprovals)}`}
            >
                Approvals
                {waiting > 0 ? (
                    <span className="rounded-full bg-accent px-2 py-0.5 text-xs font-bold text-on-accent">
                        {waiting}
                        <span className="sr-only"> waiting</span>
                    </span>
                ) : null}
            </Link>
            <Link
                href="/parent/check-work"
                aria-current={onCheckWork ? "page" : undefined}
                className={`${base} ${state(onCheckWork)}`}
            >
                Check work
                {toCheck > 0 ? (
                    <span className="rounded-full bg-accent px-2 py-0.5 text-xs font-bold text-on-accent">
                        {toCheck}
                        <span className="sr-only"> to check</span>
                    </span>
                ) : null}
            </Link>
            <Link
                href="/parent"
                aria-current={pathname === "/parent" ? "page" : undefined}
                className={`${base} ${state(pathname === "/parent")}`}
            >
                My children
            </Link>
            <Link
                href="/parent/settings"
                aria-current={onSettings ? "page" : undefined}
                className={`${base} ${state(onSettings)}`}
            >
                Settings
            </Link>
        </nav>
    );
}
