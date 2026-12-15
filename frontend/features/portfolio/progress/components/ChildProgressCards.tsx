import type { ProgressView } from "../progressView";
import { BadgeRow } from "./BadgeRow";
import { PillarLevels } from "./PillarLevels";

/** The two Home cards. Nothing renders when progress could not be loaded. */
export function ChildProgressCards({
    progress,
}: Readonly<{ progress: ProgressView | null | undefined }>) {
    if (!progress) return null;
    return (
        <div className="flex flex-wrap items-start gap-6">
            <div className="min-w-0 flex-[1_1_300px]">
                <PillarLevels pillars={progress.pillars} />
            </div>
            <div className="min-w-0 flex-[1_1_300px]">
                <BadgeRow badges={progress.badges} />
            </div>
        </div>
    );
}
