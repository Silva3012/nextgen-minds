import type { ReactNode } from "react";

type TextFieldProps = {
    id: string;
    label: string;
    type: "text" | "email" | "password";
    value: string;
    onChange: (value: string) => void;
    placeholder?: string;
    autoComplete?: string;
    inputMode?: "numeric";
    maxLength?: number;
    error?: ReactNode;
    /** Short help shown under the field. */
    hint?: ReactNode;
    autoCapitalize?: "none" | "characters";
};

export function TextField({
    id,
    label,
    type,
    value,
    onChange,
    placeholder,
    autoComplete,
    inputMode,
    maxLength,
    error,
    hint,
    autoCapitalize,
}: TextFieldProps) {
    const errorId = `${id}-error`;
    const hintId = `${id}-hint`;
    const describedBy =
        [hint ? hintId : undefined, error ? errorId : undefined]
            .filter(Boolean)
            .join(" ") || undefined;
    return (
        <div className="flex flex-col gap-1.5">
            <label htmlFor={id} className="text-sm font-semibold">
                {label}
            </label>
            <input
                id={id}
                name={id}
                type={type}
                value={value}
                placeholder={placeholder}
                autoComplete={autoComplete}
                inputMode={inputMode}
                maxLength={maxLength}
                aria-invalid={error ? true : undefined}
                aria-describedby={describedBy}
                autoCapitalize={autoCapitalize}
                spellCheck={autoCapitalize ? false : undefined}
                onChange={(e) => onChange(e.target.value)}
                className={`h-12 rounded-input border bg-background px-3.5 text-[15px] text-foreground placeholder:text-muted/70 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent ${error ? "border-warning" : "border-input-border"}`}
            />
            {hint ? (
                <p id={hintId} className="text-sm text-muted">
                    {hint}
                </p>
            ) : null}
            {error ? (
                <p id={errorId} className="text-sm text-warning">
                    {error}
                </p>
            ) : null}
        </div>
    );
}
