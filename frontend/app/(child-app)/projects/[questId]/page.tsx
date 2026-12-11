import type { Metadata } from "next";
import { QuestReview } from "@/features/quests/components/QuestReview";

export const metadata: Metadata = { title: "Your project idea" };

type PageProps = { params: Promise<{ questId: string }> };

export default async function ProjectIdeaPage({ params }: PageProps) {
    const { questId } = await params;
    return <QuestReview questId={questId} />;
}
