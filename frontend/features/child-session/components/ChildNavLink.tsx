"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

type ChildNavLinkProps = { href: string; children: React.ReactNode };

/** A pill link in the child's top bar; the page you are on is highlighted. */
export function ChildNavLink({ href, children }: ChildNavLinkProps) {
    const pathname = usePathname();
    const current = href === "/" ? pathname === "/" : pathname.startsWith(href);
    return (
        <Link
            href={href}
            aria-current={current ? "page" : undefined}
            className={`inline-flex min-h-11 items-center whitespace-nowrap rounded-full px-4 text-[15px] font-semibold ${current ? "bg-surface text-foreground hover:text-foreground" : "text-muted hover:text-foreground"}`}
        >
            {children}
        </Link>
    );
}
