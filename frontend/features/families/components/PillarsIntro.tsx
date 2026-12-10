const pillars = [
    { name: "Create", text: "Design, story, sound", color: "text-create" },
    { name: "Discover", text: "Test how things work", color: "text-discover" },
    { name: "Engineer", text: "Build it so it works", color: "text-engineer" },
    { name: "Build", text: "Price it, pitch it, sell it", color: "text-build" },
] as const;

export function PillarsIntro() {
    return (
        <section className="flex min-w-0 flex-[1_1_420px] flex-col gap-5">
            <span className="self-start rounded-full bg-border px-3 py-1.5 text-[13px] font-semibold">
                For parents and guardians
            </span>
            <h1 className="font-heading text-4xl leading-[1.08] sm:text-5xl">
                Help your child turn curiosity into real projects
            </h1>
            <p className="max-w-[520px] text-[17px] leading-normal text-muted">
                Your child picks what they love. NextGen Minds turns it into a
                hands-on project that uses art, science, technology and
                business. You approve every project before they start.
            </p>
            <ul className="grid max-w-[520px] grid-cols-2 gap-3">
                {pillars.map((p) => (
                    <li
                        key={p.name}
                        className="flex flex-col gap-1 rounded-card-sm bg-surface p-3.5"
                    >
                        <span className={`font-bold ${p.color}`}>{p.name}</span>
                        <span className="text-sm text-muted">{p.text}</span>
                    </li>
                ))}
            </ul>
        </section>
    );
}
