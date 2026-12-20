import { ChildPickerSkeleton } from "@/features/child-session/components/ChildPickerSkeleton";

export default function Loading() {
    return (
        <>
            <h1 className="text-center font-heading text-4xl">
                Who&apos;s building today?
            </h1>
            <ChildPickerSkeleton />
        </>
    );
}
