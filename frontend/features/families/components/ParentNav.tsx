import { TopNav } from "@/components/TopNav";
import { SignOutButton } from "./SignOutButton";

type ParentNavProps = { displayName: string };

export function ParentNav({ displayName }: ParentNavProps) {
    return (
        <TopNav>
            <div className="flex flex-wrap items-center gap-4">
                <span className="text-[15px] text-muted">{displayName}</span>
                <SignOutButton />
            </div>
        </TopNav>
    );
}
