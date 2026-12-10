type FormMessageProps = { children: React.ReactNode };

export function FormMessage({ children }: FormMessageProps) {
    return (
        <p
            role="alert"
            className="rounded-input border border-warning px-3.5 py-3 text-sm text-warning"
        >
            {children}
        </p>
    );
}
