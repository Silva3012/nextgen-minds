import { starLabel, starValues, type Stars } from "../ratingsView";

type StarChoiceProps = {
    name: string;
    questTitle: string;
    stars: Stars | null;
    onChange: (stars: Stars) => void;
    error?: string;
    errorId: string;
};

/** Five real radio inputs styled as pills; the chosen one also shows a tick, not only colour. */
export function StarChoice({
    name,
    questTitle,
    stars,
    onChange,
    error,
    errorId,
}: StarChoiceProps) {
    return (
        <fieldset
            aria-describedby={error ? errorId : undefined}
            className="flex flex-col gap-2"
        >
            <legend className="mb-2 text-sm text-muted">
                Your rating for {questTitle}
            </legend>
            <div className="flex flex-wrap gap-2">
                {starValues.map((value) => (
                    <label
                        key={value}
                        className="inline-flex min-h-11 min-w-11 cursor-pointer items-center justify-center gap-1 rounded-full border-2 border-input-border px-4 font-bold has-checked:border-accent has-checked:bg-accent has-checked:text-on-accent has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-accent"
                    >
                        <input
                            type="radio"
                            name={name}
                            value={value}
                            checked={stars === value}
                            onChange={() => onChange(value)}
                            aria-label={starLabel(value)}
                            className="sr-only"
                        />
                        <span aria-hidden="true">
                            {stars === value ? "✓ " : ""}
                            {value} ★
                        </span>
                    </label>
                ))}
            </div>
            {error ? (
                <p id={errorId} role="alert" className="text-sm text-warning">
                    {error}
                </p>
            ) : null}
        </fieldset>
    );
}
