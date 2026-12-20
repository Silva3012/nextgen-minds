"use client";

import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";
import { TextField } from "@/components/TextField";
import { FormMessage } from "@/features/families/components/FormMessage";
import { CONFIRMATION_WORD, canDelete } from "../deleteFamily";
import { useDeleteFamily } from "../hooks/useDeleteFamily";

const deletedItems = [
    "Your account and your children.",
    "All their projects, missions, reflections and ratings.",
    "All the photos and audio of their work.",
    "Projects you shared in the library. Other families keep their own copies.",
];

const keptItems = [
    "Anonymous records of what our AI cost to run. They have no names or emails.",
    "Technical logs with ids and counts only, for up to 30 days.",
    "Database backups, for up to 7 days.",
];

function List({ items }: Readonly<{ items: readonly string[] }>) {
    return (
        <ul className="list-disc pl-6">
            {items.map((item) => (
                <li key={item}>{item}</li>
            ))}
        </ul>
    );
}

/** Explains what goes, then asks for the password and the word DELETE. */
export function DeleteSection() {
    const router = useRouter();
    const deleteFamily = useDeleteFamily();
    const [password, setPassword] = useState("");
    const [confirmation, setConfirmation] = useState("");

    const failure =
        deleteFamily.data && !deleteFamily.data.ok
            ? deleteFamily.data.errors
            : undefined;
    const ready = canDelete(password, confirmation);

    function onSubmit(event: FormEvent) {
        event.preventDefault();
        if (!ready || deleteFamily.isPending) return;
        deleteFamily.mutate(
            { password, confirmation },
            {
                onSuccess: (outcome) => {
                    if (outcome.ok) router.replace("/goodbye");
                },
            },
        );
    }

    return (
        <section
            aria-labelledby="delete-heading"
            className="flex flex-col gap-4 rounded-card border border-warning bg-surface p-7"
        >
            <h2 id="delete-heading" className="font-heading text-2xl">
                Delete your family
            </h2>
            <p>
                This is for good. We cannot get anything back. Download your
                data first if you want to keep it.
            </p>
            <div className="flex flex-col gap-2">
                <h3 className="font-semibold">What we delete</h3>
                <List items={deletedItems} />
            </div>
            <div className="flex flex-col gap-2 text-muted">
                <h3 className="font-semibold text-foreground">What we keep</h3>
                <List items={keptItems} />
            </div>
            <form
                onSubmit={onSubmit}
                className="flex max-w-[480px] flex-col gap-4"
            >
                <TextField
                    id="delete-password"
                    label="Your password"
                    type="password"
                    value={password}
                    onChange={setPassword}
                    autoComplete="current-password"
                    error={failure?.fields.password}
                />
                <TextField
                    id="delete-confirmation"
                    label={`Type ${CONFIRMATION_WORD} to confirm`}
                    type="text"
                    value={confirmation}
                    onChange={setConfirmation}
                    autoComplete="off"
                    autoCapitalize="characters"
                    hint={`Type ${CONFIRMATION_WORD} in capital letters.`}
                    error={failure?.fields.confirmation}
                />
                {failure?.form ? (
                    <FormMessage>{failure.form}</FormMessage>
                ) : null}
                {deleteFamily.isError ? (
                    <FormMessage>
                        We can&apos;t reach the app. Check your internet and try
                        again.
                    </FormMessage>
                ) : null}
                <button
                    type="submit"
                    disabled={!ready || deleteFamily.isPending}
                    className="h-[52px] self-start rounded-full bg-warning px-7 text-base font-bold text-on-accent hover:opacity-90 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-warning disabled:cursor-not-allowed disabled:opacity-60"
                >
                    {deleteFamily.isPending
                        ? "Deleting…"
                        : "Delete my family for good"}
                </button>
            </form>
        </section>
    );
}
