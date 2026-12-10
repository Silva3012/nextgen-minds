import { redirect } from "next/navigation";
import { getCurrentAdult } from "@/features/families/api/getCurrentAdult";
import { ParentNav } from "@/features/families/components/ParentNav";

export const dynamic = "force-dynamic";

export default async function ParentLayout({
    children,
}: Readonly<{ children: React.ReactNode }>) {
    const adult = await getCurrentAdult();
    if (!adult) redirect("/signin");

    return (
        <>
            <ParentNav displayName={adult.displayName} />
            <main className="mx-auto max-w-[1200px] px-6 pt-10 pb-16">
                {children}
            </main>
        </>
    );
}
