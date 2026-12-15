import { badgeDetail, pillarDotClass, type BadgeView } from "../progressView";

/** "My badges": newest first. A badge's mark is coloured by pillar, but its name is always written. */
export function BadgeRow({
    badges,
    heading = "My badges",
}: Readonly<{ badges: readonly BadgeView[]; heading?: string }>) {
    return (
        <section
            aria-labelledby="badges-heading"
            className="flex min-w-0 flex-col gap-3"
        >
            <h2
                id="badges-heading"
                className="text-[13px] font-semibold tracking-[0.06em] text-muted uppercase"
            >
                {heading}
            </h2>
            {badges.length === 0 ? (
                <p className="text-[15px] text-muted">
                    Finish a mission to get your first badge.
                </p>
            ) : (
                <ul className="flex flex-wrap gap-3">
                    {badges.map((badge) => {
                        const detail = badgeDetail(badge);
                        return (
                            <li
                                key={badge.key}
                                className="flex items-center gap-2.5 rounded-full bg-surface py-2 pr-4 pl-3"
                            >
                                <span
                                    aria-hidden="true"
                                    className={`size-3.5 shrink-0 rounded-full ${pillarDotClass(badge.pillar)}`}
                                />
                                <span className="flex flex-col">
                                    <span className="text-[15px] font-bold">
                                        {badge.title}
                                    </span>
                                    {detail ? (
                                        <span className="text-xs text-muted">
                                            {detail}
                                        </span>
                                    ) : null}
                                </span>
                            </li>
                        );
                    })}
                </ul>
            )}
        </section>
    );
}
