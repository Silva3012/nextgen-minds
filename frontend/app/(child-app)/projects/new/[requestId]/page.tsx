import type { Metadata } from "next";
import { RequestStatus } from "@/features/quests/components/RequestStatus";

export const metadata: Metadata = { title: "Making your project" };

type PageProps = { params: Promise<{ requestId: string }> };

export default async function ProjectStatusPage({ params }: PageProps) {
    const { requestId } = await params;
    return <RequestStatus requestId={requestId} />;
}
