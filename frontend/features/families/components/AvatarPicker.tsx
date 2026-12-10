import {
    avatarClasses,
    avatarKeys,
    avatarLabels,
    type AvatarKey,
} from "../children";

type AvatarPickerProps = {
    value: AvatarKey | "";
    onChange: (value: AvatarKey) => void;
    error?: string;
};

export function AvatarPicker({ value, onChange, error }: AvatarPickerProps) {
    return (
        <fieldset
            aria-describedby={error ? "avatar-error" : undefined}
            className="flex flex-col gap-1.5"
        >
            <legend className="mb-1.5 text-sm font-semibold">
                Pick a colour
            </legend>
            <div className="flex flex-wrap gap-3">
                {avatarKeys.map((key) => (
                    <label
                        key={key}
                        className="relative flex size-12 cursor-pointer items-center justify-center"
                    >
                        <input
                            type="radio"
                            name="avatar"
                            value={key}
                            checked={value === key}
                            onChange={() => onChange(key)}
                            className="peer sr-only"
                        />
                        <span
                            className={`size-11 rounded-full border-2 border-transparent peer-checked:border-foreground peer-checked:ring-2 peer-checked:ring-offset-2 peer-checked:ring-offset-surface peer-checked:ring-foreground peer-focus-visible:outline-2 peer-focus-visible:outline-offset-4 peer-focus-visible:outline-accent ${avatarClasses[key]}`}
                        />
                        <span className="sr-only">{avatarLabels[key]}</span>
                    </label>
                ))}
            </div>
            {error ? (
                <p id="avatar-error" className="text-sm text-warning">
                    {error}
                </p>
            ) : null}
        </fieldset>
    );
}
