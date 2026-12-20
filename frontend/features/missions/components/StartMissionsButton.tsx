"use client";

import { useMutation } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { findAssignmentForQuest } from "../api/missionCalls";

/** On an approved project: find its missions and open the player. */
export function StartMissionsButton({
    questId,
}: Readonly<{ questId: string }>) {
    const router = useRouter();
    const start = useMutation({
        mutationFn: () => findAssignmentForQuest(questId),
        onSuccess: (outcome) => {
            if (outcome.kind === "found")
                router.push(`/missions/${outcome.assignmentId}`);
            if (outcome.kind === "signed_out") router.replace("/login/child");
        },
    });
    const failed =
        start.isError ||
        (start.data !== undefined &&
            start.data.kind !== "found" &&
            start.data.kind !== "signed_out");
    return (
        <div className="flex flex-col gap-2">
            <button
                type="button"
                disabled={start.isPending || start.data?.kind === "found"}
                onClick={() => start.mutate()}
                className="flex h-[52px] w-full items-center justify-center rounded-full bg-accent px-6 text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
            >
                {start.isPending || start.data?.kind === "found"
                    ? "Opening…"
                    : "Start missions"}
            </button>
            <p role="status" className="min-h-5 text-sm text-warning">
                {failed ? "We can't open the missions. Please try again." : ""}
            </p>
        </div>
    );
}
