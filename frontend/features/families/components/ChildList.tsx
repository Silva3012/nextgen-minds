"use client";

import { useState } from "react";
import { useChildren } from "../hooks/useChildren";
import { ChildLevelsLine } from "@/features/portfolio/progress/components/ChildLevelsLine";
import { PdfDownloadLink } from "@/features/portfolio/projects/components/PdfDownloadLink";
import { ChildAvatar } from "./ChildAvatar";
import { ChildTilesSkeleton } from "./ChildTilesSkeleton";
import { SetPinForm } from "./SetPinForm";

export function ChildList() {
    const { data, isPending, isError, refetch } = useChildren();
    const [openId, setOpenId] = useState<string>();
    const [savedName, setSavedName] = useState<string>();

    if (isPending) return <ChildTilesSkeleton />;
    if (isError)
        return (
            <div className="flex flex-col items-start gap-2">
                <p role="alert" className="text-warning">
                    We could not load your children.
                </p>
                <button
                    type="button"
                    onClick={() => void refetch()}
                    className="min-h-11 rounded-full border border-input-border px-5 font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                >
                    Try again
                </button>
            </div>
        );
    if (data.length === 0)
        return (
            <p className="text-muted">
                No children yet. Add your first child here.
            </p>
        );

    return (
        <div className="flex flex-col gap-4">
            <p role="status" className="text-sm text-build">
                {savedName ? `${savedName}\u2019s new PIN is saved.` : null}
            </p>
            <ul aria-label="Your children" className="flex flex-wrap gap-4">
                {data.map((child) => {
                    const isOpen = openId === child.id;
                    return (
                        <li
                            key={child.id}
                            className={`flex flex-col items-center gap-2.5 rounded-card-sm bg-background px-2 py-4 ${isOpen ? "w-full px-4" : "w-44"}`}
                        >
                            <ChildAvatar
                                name={child.displayName}
                                avatar={child.avatar}
                            />
                            <span className="max-w-full break-words text-center text-[15px] font-semibold">
                                {child.displayName}
                            </span>
                            <span className="text-xs text-muted">
                                Age {child.ageBand}
                            </span>
                            <ChildLevelsLine childId={child.id} />
                            <PdfDownloadLink
                                href={`/api/parent/children/${child.id}/portfolio.pdf`}
                                ariaLabel={`Download portfolio (PDF) for ${child.displayName}`}
                            >
                                Download portfolio (PDF)
                            </PdfDownloadLink>
                            {isOpen ? (
                                <SetPinForm
                                    childId={child.id}
                                    childName={child.displayName}
                                    onCancel={() => setOpenId(undefined)}
                                    onSaved={() => {
                                        setOpenId(undefined);
                                        setSavedName(child.displayName);
                                    }}
                                />
                            ) : (
                                <button
                                    type="button"
                                    onClick={() => {
                                        setSavedName(undefined);
                                        setOpenId(child.id);
                                    }}
                                    aria-label={`New PIN for ${child.displayName}`}
                                    className="min-h-11 rounded-full border border-input-border px-4 text-sm font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                                >
                                    New PIN
                                </button>
                            )}
                        </li>
                    );
                })}
            </ul>
        </div>
    );
}
