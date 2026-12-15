import Link from "next/link";
import { ChildAvatar } from "@/features/families/components/ChildAvatar";
import { ChildNavLink } from "./ChildNavLink";
import { LogOutButton } from "./LogOutButton";

type ChildHomeNavProps = { displayName: string; avatar: string };

/** Top bar for a child: brand, Home, New project, My projects and who is logged in. */
export function ChildHomeNav({ displayName, avatar }: ChildHomeNavProps) {
    return (
        <header className="border-b border-border">
            <div className="mx-auto flex max-w-[1200px] flex-wrap items-center gap-x-8 gap-y-3 px-6 py-3.5">
                <Link
                    href="/"
                    className="inline-flex min-h-11 items-center font-heading text-xl font-bold text-foreground hover:text-foreground"
                >
                    NextGen Minds
                </Link>
                <nav aria-label="Main" className="flex flex-1 gap-1.5">
                    <ChildNavLink href="/">Home</ChildNavLink>
                    <ChildNavLink href="/projects/new">
                        New project
                    </ChildNavLink>
                    <ChildNavLink href="/portfolio">My projects</ChildNavLink>
                </nav>
                <div className="flex items-center gap-3">
                    <ChildAvatar name={displayName} avatar={avatar} size="md" />
                    <span className="text-sm font-semibold">{displayName}</span>
                    <LogOutButton />
                </div>
            </div>
        </header>
    );
}
