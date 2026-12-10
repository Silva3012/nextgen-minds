"use client";

import { useState, type FormEvent } from "react";
import { PrimaryButton } from "@/components/PrimaryButton";
import { TextField } from "@/components/TextField";
import { checkPinPair, type AddChildErrors } from "../children";
import { useSetChildPin } from "../hooks/useChildren";
import { FormMessage } from "./FormMessage";

type SetPinFormProps = {
    childId: string;
    childName: string;
    onSaved: () => void;
    onCancel: () => void;
};

export function SetPinForm({
    childId,
    childName,
    onSaved,
    onCancel,
}: SetPinFormProps) {
    const setPin = useSetChildPin();
    const [pin, setPinValue] = useState("");
    const [confirmPin, setConfirmPin] = useState("");
    const [localErrors, setLocalErrors] = useState<AddChildErrors>();

    const outcome = setPin.data;
    const serverErrors = outcome && !outcome.ok ? outcome.errors : undefined;
    const errors = localErrors ?? serverErrors;

    function onSubmit(event: FormEvent) {
        event.preventDefault();
        const fields = checkPinPair(pin, confirmPin);
        const invalid = Object.keys(fields).length > 0;
        setLocalErrors(invalid ? { fields } : undefined);
        if (invalid) return;
        setPin.mutate(
            { id: childId, pin },
            {
                onSuccess: (result) => {
                    if (result.ok) {
                        onSaved();
                        return;
                    }
                    setPinValue("");
                    setConfirmPin("");
                },
            },
        );
    }

    return (
        <form
            onSubmit={onSubmit}
            noValidate
            className="flex w-full min-w-0 max-w-[480px] flex-col gap-4 text-left"
        >
            <h3 className="font-heading text-lg">New PIN for {childName}</h3>
            <p className="text-[13px] text-muted">
                Your child types this PIN to log in. We do not show it again, so
                write it down.
            </p>
            <TextField
                id={`pin-${childId}`}
                label="New PIN (4 digits)"
                type="password"
                value={pin}
                onChange={setPinValue}
                autoComplete="off"
                inputMode="numeric"
                maxLength={4}
                error={errors?.fields.pin}
            />
            <TextField
                id={`confirmPin-${childId}`}
                label="Type the PIN again"
                type="password"
                value={confirmPin}
                onChange={setConfirmPin}
                autoComplete="off"
                inputMode="numeric"
                maxLength={4}
                error={errors?.fields.confirmPin}
            />
            {errors?.form ? <FormMessage>{errors.form}</FormMessage> : null}
            {setPin.isError ? (
                <FormMessage>
                    We can&apos;t reach the app. Check your internet and try
                    again.
                </FormMessage>
            ) : null}
            <div className="flex flex-wrap gap-3">
                <PrimaryButton disabled={setPin.isPending}>
                    {setPin.isPending ? "Saving…" : "Save PIN"}
                </PrimaryButton>
                <button
                    type="button"
                    onClick={onCancel}
                    className="h-[52px] rounded-full border border-input-border px-7 text-base font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                >
                    Cancel
                </button>
            </div>
        </form>
    );
}
