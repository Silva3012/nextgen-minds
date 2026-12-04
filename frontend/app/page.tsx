import { getHealthView } from "@/features/health/api/getHealth";
import { HealthStatus } from "@/features/health/components/HealthStatus";

export const dynamic = "force-dynamic";

export default async function HomePage() {
    const view = await getHealthView();
    return (
        <>
            <div className="flex flex-col gap-1.5">
                <h1 className="font-heading text-4xl leading-tight">
                    NextGen Minds
                </h1>
                <p className="text-[17px] text-muted">
                    Here is how the app is doing right now.
                </p>
            </div>
            <HealthStatus view={view} />
        </>
    );
}
