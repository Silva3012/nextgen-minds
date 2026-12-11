import {
    adultHelpItems,
    needText,
    timeText,
    type QuestView,
} from "../questView";

/** "You'll need", "Adult helps with" and "Time". The buttons are added by the caller. */
export function QuestSidePanel({
    view,
    children,
}: Readonly<{ view: QuestView; children?: React.ReactNode }>) {
    const adult = adultHelpItems(view);
    return (
        <aside className="flex min-w-0 flex-[1_1_320px] flex-col gap-[18px] rounded-card bg-surface p-6">
            <Block title="You'll need">
                <p>{needText(view)}</p>
            </Block>
            {adult.length > 0 ? (
                <Block title="Adult helps with" titleClass="text-warning">
                    <ul className="flex flex-col gap-1">
                        {adult.map((item) => (
                            <li key={item}>{item}</li>
                        ))}
                    </ul>
                </Block>
            ) : null}
            <Block title="Time">
                <p>{timeText(view)}</p>
            </Block>
            {children}
        </aside>
    );
}

function Block({
    title,
    titleClass = "",
    children,
}: Readonly<{
    title: string;
    titleClass?: string;
    children: React.ReactNode;
}>) {
    return (
        <div className="flex flex-col gap-1 text-sm leading-normal">
            <h2 className={`font-bold ${titleClass}`}>{title}</h2>
            <div className="text-foreground/90">{children}</div>
        </div>
    );
}
