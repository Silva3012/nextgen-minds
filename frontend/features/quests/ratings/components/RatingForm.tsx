"use client";

import { useId, useState } from "react";
import { useSaveRating } from "../hooks/useRatings";
import {
    commentMaxLength,
    commentToSend,
    counterText,
    unknownNote,
    type RatableProject,
    type RatingFieldErrors,
    type Stars,
} from "../ratingsView";
import { StarChoice } from "./StarChoice";

type RatingFormProps = {
    project: RatableProject;
    onDone: () => void;
    onStale: () => void;
    onLocked: () => void;
};

/** Star choice (radios), optional comment, and Save for one project. */
export function RatingForm({
    project,
    onDone,
    onStale,
    onLocked,
}: Readonly<RatingFormProps>) {
    const uid = useId();
    const save = useSaveRating();
    const [stars, setStars] = useState<Stars | null>(project.stars);
    const [comment, setComment] = useState(project.comment ?? "");
    const [errors, setErrors] = useState<RatingFieldErrors>({});
    const [failed, setFailed] = useState("");

    function onSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
        event.preventDefault();
        setFailed("");
        if (stars === null) {
            setErrors({ stars: "Please choose between 1 and 5 stars." });
            return;
        }
        setErrors({});
        save.mutate(
            {
                questId: project.questId,
                stars,
                comment: commentToSend(comment),
            },
            {
                onSuccess: (result) => {
                    if (result.kind === "saved") onDone();
                    else if (result.kind === "invalid")
                        setErrors(result.errors);
                    else if (result.kind === "stale") onStale();
                    else if (
                        result.kind === "locked" ||
                        result.kind === "signed_out"
                    )
                        onLocked();
                    else setFailed(unknownNote);
                },
                onError: () => setFailed(unknownNote),
            },
        );
    }

    const commentId = `${uid}-comment`;
    return (
        <form onSubmit={onSubmit} noValidate className="flex flex-col gap-3">
            <StarChoice
                name={`${uid}-stars`}
                questTitle={project.questTitle}
                stars={stars}
                onChange={setStars}
                error={errors.stars}
                errorId={`${uid}-stars-error`}
            />
            <div className="flex flex-col gap-1">
                <label htmlFor={commentId} className="text-sm text-muted">
                    Comment (optional)
                </label>
                <textarea
                    id={commentId}
                    value={comment}
                    onChange={(e) => setComment(e.target.value)}
                    rows={3}
                    maxLength={commentMaxLength}
                    aria-invalid={errors.comment ? true : undefined}
                    aria-describedby={
                        errors.comment ? `${commentId}-error` : undefined
                    }
                    className="rounded-input border-2 border-input-border bg-surface p-3 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                />
                <p className="self-end text-xs text-muted">
                    {counterText(comment)}
                </p>
                {errors.comment ? (
                    <p
                        id={`${commentId}-error`}
                        role="alert"
                        className="text-sm text-warning"
                    >
                        {errors.comment}
                    </p>
                ) : null}
            </div>
            {failed ? (
                <p role="alert" className="text-sm text-warning">
                    {failed}
                </p>
            ) : null}
            <div>
                <button
                    type="submit"
                    disabled={save.isPending}
                    className="inline-flex h-11 items-center justify-center rounded-full bg-accent px-8 font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
                >
                    {save.isPending ? "Saving…" : "Save"}
                </button>
            </div>
        </form>
    );
}
