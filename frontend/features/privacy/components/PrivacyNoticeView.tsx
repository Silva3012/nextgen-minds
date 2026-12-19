import { CONSENT_VERSION } from "@/features/families/consentVersion";
import { privacyNotice, type NoticeBlock } from "../privacyNotice";

function Block({ block }: Readonly<{ block: NoticeBlock }>) {
    if (block.kind === "paragraph") return <p>{block.text}</p>;
    return (
        <ul className="list-disc pl-6 text-muted">
            {block.items.map((item) => (
                <li key={item}>{item}</li>
            ))}
        </ul>
    );
}

/** The privacy notice, rendered as text from the content file. */
export function PrivacyNoticeView() {
    return (
        <article className="flex max-w-[640px] flex-col gap-4">
            <h1 className="font-heading text-4xl leading-tight">
                {privacyNotice.title}
            </h1>
            {privacyNotice.intro.map((text) => (
                <p key={text} className="text-muted">
                    {text}
                </p>
            ))}
            <p>
                Version: <strong>{CONSENT_VERSION}</strong>
            </p>
            {privacyNotice.sections.map((section) => (
                <section
                    key={section.id}
                    aria-labelledby={`notice-${section.id}`}
                    className="flex flex-col gap-3"
                >
                    <h2
                        id={`notice-${section.id}`}
                        className="font-heading text-2xl"
                    >
                        {section.heading}
                    </h2>
                    {section.blocks.map((block, index) => (
                        // Content is static, so position is a stable key here.
                        <Block key={`${section.id}-${index}`} block={block} />
                    ))}
                </section>
            ))}
        </article>
    );
}
