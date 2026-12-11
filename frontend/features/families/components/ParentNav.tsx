import { TopNav } from "@/components/TopNav";
import { ParentNavLinks } from "@/features/approvals/components/ParentNavLinks";
import { SignOutButton } from "./SignOutButton";

type ParentNavProps = { displayName: string; waiting: number };

export function ParentNav({ displayName, waiting }: ParentNavProps) {
    return (
        <TopNav>
            <div className="flex flex-wrap items-center gap-x-6 gap-y-2">
                <ParentNavLinks waiting={waiting} />
                <span className="text-[15px] text-muted">{displayName}</span>
                <SignOutButton />
            </div>
        </TopNav>
    );
}
