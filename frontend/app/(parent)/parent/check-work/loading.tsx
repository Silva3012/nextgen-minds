import { CardListSkeleton } from "@/components/CardListSkeleton";

export default function Loading() {
    return (
        <div className="flex flex-col gap-6">
            <h1 className="font-heading text-4xl leading-tight">Check work</h1>
            <p className="max-w-[640px] text-muted">
                Look at the photos or voice notes. If the work is real, confirm
                it. Confirmed missions help your child level up.
            </p>
            <CardListSkeleton label="Getting finished missions" />
        </div>
    );
}
