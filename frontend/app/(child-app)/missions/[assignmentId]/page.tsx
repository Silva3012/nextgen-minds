import type { Metadata } from "next";
import { MissionPlayer } from "@/features/missions/components/MissionPlayer";

export const metadata: Metadata = { title: "Your mission" };

type PageProps = { params: Promise<{ assignmentId: string }> };

export default async function MissionPage({ params }: PageProps) {
    const { assignmentId } = await params;
    return <MissionPlayer assignmentId={assignmentId} />;
}
