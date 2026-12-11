import { redirect } from "next/navigation";
import { getChildSession } from "@/features/child-session/api/getChildSession";
import { ChildHomeNav } from "@/features/child-session/components/ChildHomeNav";

export const dynamic = "force-dynamic";

/** Pages only a logged-in child can open. Without a child session: back to the picker. */
export default async function ChildAppLayout({
    children,
}: Readonly<{ children: React.ReactNode }>) {
    const child = await getChildSession();
    if (!child) redirect("/login/child");
    return (
        <>
            <ChildHomeNav
                displayName={child.displayName}
                avatar={child.avatar}
            />
            <main className="mx-auto max-w-[1200px] px-6 pt-10 pb-16">
                {children}
            </main>
        </>
    );
}
