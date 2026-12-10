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
}: TextFieldProps) {
    const errorId = `${id}-error`;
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
                aria-describedby={error ? errorId : undefined}
                onChange={(e) => onChange(e.target.value)}
                className={`h-12 rounded-input border bg-background px-3.5 text-[15px] text-foreground placeholder:text-muted/70 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent ${error ? "border-warning" : "border-input-border"}`}
            />
            {error ? (
                <p id={errorId} className="text-sm text-warning">
                    {error}
                </p>
            ) : null}
        </div>
    );
}
