"use client";

import { useState, type FormEvent } from "react";
import { PrimaryButton } from "@/components/PrimaryButton";
import { TextField } from "@/components/TextField";
import {
    checkChildForm,
    type AddChildErrors,
    type AgeBand,
    type AvatarKey,
} from "../children";
import { useAddChild } from "../hooks/useChildren";
import { AgeBandPicker } from "./AgeBandPicker";
import { AvatarPicker } from "./AvatarPicker";
import { FormMessage } from "./FormMessage";

export function AddChildForm() {
    const addChild = useAddChild();
    const [name, setName] = useState("");
    const [avatar, setAvatar] = useState<AvatarKey | "">("");
    const [ageBand, setAgeBand] = useState<AgeBand | "">("");
    const [pin, setPin] = useState("");
    const [confirmPin, setConfirmPin] = useState("");
    const [localErrors, setLocalErrors] = useState<AddChildErrors>();

    const outcome = addChild.data;
    const serverErrors = outcome && !outcome.ok ? outcome.errors : undefined;
    const errors = localErrors ?? serverErrors;

    function clear() {
        setName("");
        setAvatar("");
        setAgeBand("");
        setPin("");
        setConfirmPin("");
    }

    function onSubmit(event: FormEvent) {
        event.preventDefault();
        const checked = checkChildForm({
            displayName: name,
            avatar,
            ageBand,
            pin,
            confirmPin,
        });
        const invalid = Object.keys(checked.fields).length > 0;
        setLocalErrors(invalid ? checked : undefined);
        if (invalid || !avatar || !ageBand) return;
        addChild.mutate(
            { displayName: name.trim(), avatar, ageBand, pin },
            {
                onSuccess: (result) => {
                    if (result.ok) {
                        clear();
                        return;
                    }
                    setPin("");
                    setConfirmPin("");
                },
            },
        );
    }

    return (
        <form
            onSubmit={onSubmit}
            noValidate
            className="flex min-w-0 max-w-[480px] flex-col gap-4"
        >
            <h3 className="font-heading text-xl">Add a child</h3>
            <TextField
                id="displayName"
                label="First name or nickname"
                type="text"
                value={name}
                onChange={setName}
                placeholder="e.g. Lwazi"
                autoComplete="off"
                maxLength={30}
                error={errors?.fields.displayName}
            />
            <AvatarPicker
                value={avatar}
                onChange={setAvatar}
                error={errors?.fields.avatar}
            />
            <AgeBandPicker
                value={ageBand}
                onChange={setAgeBand}
                error={errors?.fields.ageBand}
            />
            <p className="text-[13px] text-muted">
                Your child types this PIN to log in. We do not show it again, so
                write it down.
            </p>
            <TextField
                id="pin"
                label="PIN (4 digits)"
                type="password"
                value={pin}
                onChange={setPin}
                autoComplete="off"
                inputMode="numeric"
                maxLength={4}
                error={errors?.fields.pin}
            />
            <TextField
                id="confirmPin"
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
            {addChild.isError ? (
                <FormMessage>
                    We can&apos;t reach the app. Check your internet and try
                    again.
                </FormMessage>
            ) : null}
            <div>
                <PrimaryButton disabled={addChild.isPending}>
                    {addChild.isPending ? "Adding…" : "Add child"}
                </PrimaryButton>
            </div>
        </form>
    );
}
