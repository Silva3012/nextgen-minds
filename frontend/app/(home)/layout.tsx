import Link from "next/link";
import { TopNav } from "@/components/TopNav";
import { getChildSession } from "@/features/child-session/api/getChildSession";
import { ChildHomeNav } from "@/features/child-session/components/ChildHomeNav";

export const dynamic = "force-dynamic";

/** `/` is the public landing, or the child's Home while a child session is active. */
export default async function HomeLayout({
    children,
}: Readonly<{ children: React.ReactNode }>) {
    const child = await getChildSession();
    return (
        <>
            {child ? (
                <ChildHomeNav
                    displayName={child.displayName}
                    avatar={child.avatar}
                />
            ) : (
                <TopNav>
                    <Link
                        href="/signin"
                        className="inline-flex min-h-11 items-center px-2 text-[15px] font-semibold"
                    >
                        Sign in
                    </Link>
                </TopNav>
            )}
            <main className="mx-auto max-w-[1200px] px-6 pt-10 pb-16">
                {children}
            </main>
        </>
    );
}
