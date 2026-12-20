import { CardListSkeleton } from "@/components/CardListSkeleton";

export default function Loading() {
    return (
        <div className="flex flex-col gap-6">
            <h1 className="font-heading text-4xl leading-tight">Approvals</h1>
            <CardListSkeleton label="Getting your projects" />
        </div>
    );
}
