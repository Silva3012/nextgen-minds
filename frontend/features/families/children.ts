import { problemCode } from "./problems";

export const avatarKeys = [
    "create",
    "discover",
    "engineer",
    "build",
    "accent",
    "warning",
] as const;
export type AvatarKey = (typeof avatarKeys)[number];

export const ageBands = ["9-10", "11-12"] as const;
export type AgeBand = (typeof ageBands)[number];

/** Full class names so Tailwind can see them. Dark text on every colour. */
export const avatarClasses: Record<AvatarKey, string> = {
    create: "bg-create text-on-accent",
    discover: "bg-discover text-on-accent",
    engineer: "bg-engineer text-on-accent",
    build: "bg-build text-on-accent",
    accent: "bg-accent text-on-accent",
    warning: "bg-warning text-on-accent",
};

export const avatarLabels: Record<AvatarKey, string> = {
    create: "Coral",
    discover: "Teal",
    engineer: "Blue",
    build: "Green",
    accent: "Yellow",
    warning: "Orange",
};

export function isAvatarKey(value: string): value is AvatarKey {
    return avatarKeys.some((k) => k === value);
}

export type AddChildField = "displayName" | "avatar" | "ageBand" | "pin";

export type AddChildErrors = {
    fields: Partial<Record<AddChildField | "confirmPin", string>>;
    form?: string;
};

const fields: readonly AddChildField[] = [
    "displayName",
    "avatar",
    "ageBand",
    "pin",
];
const easyPinMessage = "Pick a PIN that is harder to guess.";

function isRecord(value: unknown): value is Record<string, unknown> {
    return typeof value === "object" && value !== null;
}

/** A PIN is exactly four digits. */
export function isValidPin(pin: string): boolean {
    return /^\d{4}$/.test(pin);
}

/** Checks the form before it is sent. Returns no errors when it is fine to submit. */
export function checkChildForm(input: {
    displayName: string;
    avatar: string;
    ageBand: string;
    pin: string;
    confirmPin: string;
}): AddChildErrors {
    const errors: AddChildErrors["fields"] = {};
    const name = input.displayName.trim();
    if (name.length < 1 || name.length > 30)
        errors.displayName = "Use 1 to 30 letters for the name.";
    if (!input.avatar) errors.avatar = "Pick a colour.";
    if (!input.ageBand) errors.ageBand = "Pick an age.";
    if (!isValidPin(input.pin)) errors.pin = "The PIN must be 4 digits.";
    else if (input.pin !== input.confirmPin)
        errors.confirmPin = "The two PINs are not the same.";
    return { fields: errors };
}

/** Turns a failed add-child response into messages the form can show. */
export function toAddChildErrors(
    status: number,
    body: unknown,
): AddChildErrors {
    if (status === 409) {
        const code = problemCode(body);
        if (code === "child_name_taken")
            return {
                fields: {
                    displayName: "You already have a child with this name.",
                },
            };
        if (code === "child_limit_reached")
            return {
                fields: {},
                form: "You can add up to 6 children. That is the limit.",
            };
    }

    const found: AddChildErrors["fields"] = {};
    if (status === 400 && isRecord(body) && isRecord(body.errors)) {
        for (const [key, value] of Object.entries(body.errors)) {
            const field = fields.find(
                (f) => f.toLowerCase() === key.toLowerCase(),
            );
            const message =
                Array.isArray(value) && typeof value[0] === "string"
                    ? value[0]
                    : undefined;
            if (field && message) found[field] = message;
        }
        // D-022: coded field errors travel in `fieldCodes`; the message in `errors` is already plain.
        if (
            isRecord(body.fieldCodes) &&
            body.fieldCodes.pin === "pin_too_easy" &&
            !found.pin
        )
            found.pin = easyPinMessage;
    }
    if (Object.keys(found).length > 0) return { fields: found };
    return { fields: {}, form: "Something went wrong. Please try again." };
}
