/** One block of text in the notice: a paragraph or a bullet list. Always rendered as plain text. */
export type NoticeBlock =
    | { kind: "paragraph"; text: string }
    | { kind: "list"; items: readonly string[] };

export type NoticeSection = {
    /** Stable id for React keys and in-page links. */
    id: string;
    heading: string;
    blocks: readonly NoticeBlock[];
};

export type PrivacyNotice = {
    title: string;
    intro: readonly string[];
    sections: readonly NoticeSection[];
};

/**
 * The privacy notice, as data. The full notice text is coming later: replace
 * this file's content (and bump CONSENT_VERSION) and nothing else changes.
 */
export const privacyNotice: PrivacyNotice = {
    title: "Privacy notice",
    intro: [
        "The full privacy notice is coming soon. This page is a placeholder until it is ready.",
    ],
    sections: [
        {
            id: "what-we-keep",
            heading: "What we keep",
            blocks: [
                {
                    kind: "list",
                    items: [
                        "We do not keep an email address for your child.",
                        "We do not keep photos of your child.",
                        "We keep photos and audio of the work your child makes.",
                    ],
                },
            ],
        },
        {
            id: "download",
            heading: "Download your data",
            blocks: [
                {
                    kind: "paragraph",
                    text: "You can download everything we hold about your family at any time. Sign in, open Settings, and choose Download.",
                },
                {
                    kind: "paragraph",
                    text: "You get one ZIP file. It has your details, your children, their projects and the photos and audio of their work.",
                },
            ],
        },
        {
            id: "delete",
            heading: "Delete your family",
            blocks: [
                {
                    kind: "paragraph",
                    text: "You can delete your family at any time. Sign in, open Settings, and choose Delete. You type your password and the word DELETE.",
                },
                {
                    kind: "paragraph",
                    text: "Deleting is immediate and cannot be undone. Your account, your children, their projects, ratings, photos and audio are all removed. This includes projects you shared in the library.",
                },
            ],
        },
        {
            id: "after-delete",
            heading: "What is kept after you delete",
            blocks: [
                {
                    kind: "list",
                    items: [
                        "Anonymous records of what our AI cost to run. They have no names, emails or family ids.",
                        "Technical logs hold ids and counts only. They are kept for up to 30 days.",
                        "Database backups are kept for up to 7 days, then they are gone too.",
                    ],
                },
            ],
        },
    ],
};
