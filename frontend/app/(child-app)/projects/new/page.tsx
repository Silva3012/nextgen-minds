import type { Metadata } from "next";
import { NewProjectForm } from "@/features/quests/components/NewProjectForm";

export const metadata: Metadata = { title: "New project" };

export default function NewProjectPage() {
    return (
        <div className="flex flex-col gap-7">
            <div className="flex flex-col gap-2">
                <h1 className="font-heading text-[40px] leading-[1.1]">
                    What are you into?
                </h1>
                <p className="text-[17px] text-muted">
                    Pick up to 3. Every project uses all four pillars: Create,
                    Discover, Engineer and Build.
                </p>
            </div>
            <NewProjectForm />
        </div>
    );
}
