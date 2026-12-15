import { pillarTag } from "@/features/quests/questView";
import { speechText, type AssignmentMission } from "../missionView";
import { CoachCard } from "./CoachCard";
import { ListenButton } from "./ListenButton";

/** The mission itself: pillar tag, title, listen button and the numbered steps. All text, never markup. */
export function MissionBody({
    mission,
}: Readonly<{ mission: AssignmentMission }>) {
    const tag = pillarTag(mission.pillar);
    return (
        <section className="flex min-w-0 flex-[3_1_520px] flex-col gap-5">
            <span
                className={`self-start rounded-full px-3 py-1.5 text-[13px] font-bold ${tag.className}`}
            >
                {tag.label}
            </span>
            <h1 className="font-heading text-4xl leading-[1.1] md:text-[40px]">
                {mission.title}
            </h1>
            <ListenButton key={mission.key} text={speechText(mission)} />
            <ol
                aria-label="Steps"
                className="flex list-decimal flex-col gap-2.5 pl-6 text-[17px] leading-normal text-foreground/90"
            >
                {mission.steps.map((step, index) => (
                    <li key={`${mission.key}-${index}`}>{step}</li>
                ))}
            </ol>
            <CoachCard question={mission.coachQuestion} />
        </section>
    );
}
