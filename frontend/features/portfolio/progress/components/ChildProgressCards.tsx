import Link from "next/link";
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
            <div className="flex min-w-0 flex-[1_1_300px] flex-col gap-1">
                <PillarLevels pillars={progress.pillars} />
                <Link
                    href="/portfolio"
                    className="inline-flex min-h-11 items-center self-start font-semibold"
                >
                    See my portfolio
                </Link>
            </div>
            <div className="min-w-0 flex-[1_1_300px]">
                <BadgeRow badges={progress.badges} />
            </div>
        </div>
    );
}
