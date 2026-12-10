import { avatarClasses, isAvatarKey } from "../children";

type ChildAvatarProps = {
    name: string;
    avatar: string;
    size?: "md" | "lg";
};

/** The child's initial in a token-coloured circle (like the child login screen). */
export function ChildAvatar({ name, avatar, size = "lg" }: ChildAvatarProps) {
    const colour = isAvatarKey(avatar)
        ? avatarClasses[avatar]
        : "bg-muted text-on-accent";
    const sizing = size === "lg" ? "size-16 text-[26px]" : "size-11 text-lg";
    return (
        <span
            aria-hidden="true"
            className={`flex shrink-0 items-center justify-center rounded-full font-bold ${sizing} ${colour}`}
        >
            {name.trim().charAt(0).toUpperCase()}
        </span>
    );
}
