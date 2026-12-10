import { ageBands, type AgeBand } from "../children";

type AgeBandPickerProps = {
    value: AgeBand | "";
    onChange: (value: AgeBand) => void;
    error?: string;
};

export function AgeBandPicker({ value, onChange, error }: AgeBandPickerProps) {
    return (
        <fieldset
            aria-describedby={error ? "ageBand-error" : undefined}
            className="flex flex-col gap-1.5"
        >
            <legend className="mb-1.5 text-sm font-semibold">Age</legend>
            <div className="flex flex-wrap gap-3">
                {ageBands.map((band) => (
                    <label
                        key={band}
                        className="relative flex min-h-11 min-w-24 cursor-pointer items-center justify-center rounded-full border border-input-border px-5 font-semibold has-[:checked]:border-accent has-[:checked]:bg-accent has-[:checked]:text-on-accent has-[:focus-visible]:outline-2 has-[:focus-visible]:outline-offset-2 has-[:focus-visible]:outline-accent"
                    >
                        <input
                            type="radio"
                            name="ageBand"
                            value={band}
                            checked={value === band}
                            onChange={() => onChange(band)}
                            className="sr-only"
                        />
                        {band}
                    </label>
                ))}
            </div>
            {error ? (
                <p id="ageBand-error" className="text-sm text-warning">
                    {error}
                </p>
            ) : null}
        </fieldset>
    );
}
