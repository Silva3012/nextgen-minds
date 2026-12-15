import { redirect } from "next/navigation";
import { TopNav } from "@/components/TopNav";
import { getWaitingCount } from "@/features/approvals/api/getWaitingCount";
import { getCheckWorkCount } from "@/features/portfolio/check-work/api/getCheckWorkCount";
import { GrownUpsGate } from "@/features/child-session/components/GrownUpsGate";
import { getAdultState } from "@/features/families/api/getCurrentAdult";
import { ParentNav } from "@/features/families/components/ParentNav";

export const dynamic = "force-dynamic";

export default async function ParentLayout({
    children,
}: Readonly<{ children: React.ReactNode }>) {
    const state = await getAdultState();
    if (state.status === "signed-out") redirect("/signin");

    if (state.status === "child-session" || state.status === "kid-mode")
        return (
            <>
                <TopNav />
                <main className="mx-auto flex max-w-[1200px] justify-center px-6 pt-10 pb-16">
                    <GrownUpsGate kidMode={state.status === "kid-mode"} />
                </main>
            </>
        );

    const [waiting, toCheck] = await Promise.all([
        getWaitingCount(),
        getCheckWorkCount(),
    ]);
    return (
        <>
            <ParentNav
                displayName={state.adult.displayName}
                waiting={waiting}
                toCheck={toCheck}
            />
            <main className="mx-auto max-w-[1200px] px-6 pt-10 pb-16">
                {children}
            </main>
        </>
    );
}
