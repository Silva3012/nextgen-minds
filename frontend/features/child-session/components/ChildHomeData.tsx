import { getCurrentAssignment } from "@/features/missions/api/getCurrentAssignment";
import { getMyProgress } from "@/features/portfolio/progress/api/getMyProgress";
import { ChildHome } from "./ChildHome";

/** Fetches the current project and progress on the server, then shows Home. Wrap in Suspense with `ChildHomeSkeleton`. */
export async function ChildHomeData({
    displayName,
}: Readonly<{ displayName: string }>) {
    const [current, progress] = await Promise.all([
        getCurrentAssignment(),
        getMyProgress(),
    ]);
    return (
        <ChildHome
            displayName={displayName}
            current={current}
            progress={progress}
        />
    );
}
