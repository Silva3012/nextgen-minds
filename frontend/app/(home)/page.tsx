import Link from "next/link";
import { getChildSession } from "@/features/child-session/api/getChildSession";
import { ChildHome } from "@/features/child-session/components/ChildHome";
import { getCurrentAssignment } from "@/features/missions/api/getCurrentAssignment";
import { getMyProgress } from "@/features/portfolio/progress/api/getMyProgress";
import { getHealthView } from "@/features/health/api/getHealth";
import { HealthStatus } from "@/features/health/components/HealthStatus";

export const dynamic = "force-dynamic";

export default async function HomePage() {
    const child = await getChildSession();
    if (child) {
        const [current, progress] = await Promise.all([
            getCurrentAssignment(),
            getMyProgress(),
        ]);
        return (
            <ChildHome
                displayName={child.displayName}
                current={current}
                progress={progress}
            />
        );
    }

    const view = await getHealthView();
    return (
        <div className="flex flex-col gap-8">
            <div className="flex flex-col gap-1.5">
                <h1 className="font-heading text-4xl leading-tight">
                    NextGen Minds
                </h1>
                <p className="text-[17px] text-muted">
                    Here is how the app is doing right now.
                </p>
                <p className="flex flex-wrap gap-x-5 gap-y-2 pt-2 font-semibold">
                    <Link
                        href="/signup"
                        className="inline-flex min-h-11 items-center"
                    >
                        Create a family account
                    </Link>
                    <Link
                        href="/signin"
                        className="inline-flex min-h-11 items-center"
                    >
                        Sign in
                    </Link>
                </p>
            </div>
            <HealthStatus view={view} />
        </div>
    );
}
