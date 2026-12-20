import { PageSkeleton } from "@/components/PageSkeleton";
import { TopNav } from "@/components/TopNav";

/**
 * Shown while a page and its layout load, when moving between areas (e.g. sign-in → parent area).
 * Each area's own `loading.tsx` takes over inside its layout.
 */
export default function Loading() {
    return (
        <>
            <TopNav />
            <main className="mx-auto max-w-[1200px] px-6 pt-10 pb-16">
                <PageSkeleton />
            </main>
        </>
    );
}
