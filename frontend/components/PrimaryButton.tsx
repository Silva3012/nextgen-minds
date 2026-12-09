type PrimaryButtonProps = {
    children: React.ReactNode;
    disabled?: boolean;
    type?: "submit" | "button";
};

export function PrimaryButton({
    children,
    disabled,
    type = "submit",
}: PrimaryButtonProps) {
    return (
        <button
            type={type}
            disabled={disabled}
            className="h-[52px] rounded-full bg-accent px-7 text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
        >
            {children}
        </button>
    );
}
